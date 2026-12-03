using System.Runtime.ExceptionServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <inheritdoc />
public sealed class InviteService(TableTopSheetsContext context, ICampaignAccess access, ICurrentUser user, TimeProvider time): IInviteService
{
  #region Constants

  /// <summary>
  ///   Players besides the DM
  /// </summary>
  public const int MaxPlayers = 8;

  private static readonly int[] ValidDays = [1, 7, 30];

  #endregion

  #region DM

  /// <inheritdoc />
  public async Task<CreatedInvite> CreateAsync(Guid campaignId, int days, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireDmAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    if (!ValidDays.Contains(days))
    {
      throw new RuleViolationException("An invite lasts 1, 7 or 30 days");
    }

    if (found.Campaign.Status != CampaignStatusEnum.Active)
    {
      throw new RuleViolationException("Invites can only be created while the campaign is active");
    }

    DateTime now = time.GetUtcNow().UtcDateTime;
    string token = InviteToken.Create();
    CampaignInvite invite = new()
    {
      Id = Guid.NewGuid(),
      CampaignId = campaignId,
      TokenHash = InviteToken.Hash(token),
      CreatedById = found.UserId,
      CreatedAt = now,
      ExpiresAt = now.AddDays(days),
    };
    // the seats are counted while the campaign row is locked, so parallel requests can't all see a free seat
    await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);
    await this.LockCampaignAsync(campaignId, cancellationToken);
    await this.EnsureFreeSeatAsync(campaignId, now, cancellationToken);
    context.CampaignInvites.Add(invite);
    await context.SaveChangesAsync(cancellationToken);
    await transaction.CommitAsync(cancellationToken);
    return new CreatedInvite(invite, token);
  }

  /// <summary>
  ///   Writes the campaign row without changing it: the row stays locked until the transaction ends (PostgreSQL), so
  ///   transactions that count seats run one after the other; SQLite serializes writers anyway
  /// </summary>
  private async Task LockCampaignAsync(Guid campaignId, CancellationToken cancellationToken)
  {
    await context.Campaigns
      .Where(entry => entry.Id == campaignId)
      .ExecuteUpdateAsync(setters => setters.SetProperty(entry => entry.Name, entry => entry.Name), cancellationToken);
  }

  private async Task EnsureFreeSeatAsync(Guid campaignId, DateTime now, CancellationToken cancellationToken)
  {
    int members = await context.CampaignMembers.CountAsync(entry => entry.CampaignId == campaignId, cancellationToken);
    int open = await context.CampaignInvites.CountAsync(
      entry => entry.CampaignId == campaignId && entry.UsedAt == null && entry.RevokedAt == null && entry.ExpiresAt > now,
      cancellationToken);
    if (members + open >= MaxPlayers)
    {
      throw new RuleViolationException($"The campaign has no free seat left (at most {MaxPlayers} players, open invites count)");
    }
  }

  /// <inheritdoc />
  public async Task<IReadOnlyList<InviteInfo>> ListAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    await access.RequireDmAsync(campaignId, cancellationToken);
    DateTime now = time.GetUtcNow().UtcDateTime;
    List<CampaignInvite> invites = await context.CampaignInvites
      .AsNoTracking()
      .Where(entry => entry.CampaignId == campaignId)
      .OrderByDescending(entry => entry.CreatedAt)
      .ToListAsync(cancellationToken);
    return invites
      .Select(entry => new InviteInfo(entry, entry.GetStatus(now)))
      .ToList();
  }

  /// <inheritdoc />
  public async Task RevokeAsync(Guid campaignId, Guid inviteId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireDmAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    CampaignInvite invite = await context.CampaignInvites
                              .SingleOrDefaultAsync(entry => entry.Id == inviteId && entry.CampaignId == campaignId, cancellationToken)
                            ?? throw new CampaignNotFoundException("Invite not found");
    DateTime now = time.GetUtcNow().UtcDateTime;
    if (invite.GetStatus(now) != InviteStatusEnum.Open)
    {
      throw new RuleViolationException("Only an open invite can be revoked");
    }

    invite.RevokedAt = now;
    await context.SaveChangesAsync(cancellationToken);
  }

  #endregion

  #region Link

  /// <inheritdoc />
  public async Task<InvitePreview> PreviewAsync(string token, CancellationToken cancellationToken = default)
  {
    CampaignInvite invite = await this.FindAsync(token, cancellationToken);
    InviteStatusEnum status = invite.GetStatus(time.GetUtcNow().UtcDateTime);
    if (status != InviteStatusEnum.Open)
    {
      return new InvitePreview(status, null, null);
    }

    string dmName = await context.Users
      .Where(entry => entry.Id == invite.Campaign!.DmUserId)
      .Select(entry => entry.UserName)
      .SingleAsync(cancellationToken);
    return new InvitePreview(status, invite.Campaign!.Name, dmName);
  }

  /// <inheritdoc />
  public async Task<Campaign> AcceptAsync(string token, Guid? characterId = null, CancellationToken cancellationToken = default)
  {
    CampaignInvite invite = await this.FindAsync(token, cancellationToken);
    Campaign campaign = invite.Campaign!;
    await this.EnsureCanJoinAsync(invite, cancellationToken);
    if (characterId is { } id && !await context.Characters.AnyAsync(entry => entry.Id == id && entry.OwnerId == user.UserId, cancellationToken))
    {
      throw new CharacterNotFoundException(id);
    }

    DbUpdateException? failure = await this.JoinAsync(invite, characterId, cancellationToken);
    if (failure != null)
    {
      await this.ResolveJoinFailureAsync(campaign.Id, failure, cancellationToken);
    }

    return campaign;
  }

  /// <summary>
  ///   Claims the invite and adds the member (and the character link) in one transaction. A database failure rolls the
  ///   transaction back and is returned, so the caller can look at it when the transaction is gone
  /// </summary>
  private async Task<DbUpdateException?> JoinAsync(CampaignInvite invite, Guid? characterId, CancellationToken cancellationToken)
  {
    await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);
    await this.LockCampaignAsync(invite.CampaignId, cancellationToken);
    await this.EnsureRoomForPlayerAsync(invite.CampaignId, cancellationToken);
    await this.ClaimAsync(invite, cancellationToken);
    context.CampaignMembers.Add(new CampaignMember
    {
      Id = Guid.NewGuid(),
      CampaignId = invite.CampaignId,
      UserId = user.UserId,
      JoinedAt = time.GetUtcNow().UtcDateTime,
    });
    if (characterId is { } attach)
    {
      context.CampaignCharacters.Add(new CampaignCharacter { Id = Guid.NewGuid(), CampaignId = invite.CampaignId, CharacterId = attach });
    }

    try
    {
      await context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      return null;
    }
    catch (DbUpdateException exception)
    {
      return exception;
    }
  }

  /// <summary>
  ///   Runs after the failed transaction is rolled back and disposed (a failed PostgreSQL transaction accepts no further
  ///   statements): a parallel request that made this user a member first is reported as such, anything else is rethrown
  /// </summary>
  private async Task ResolveJoinFailureAsync(Guid campaignId, DbUpdateException failure, CancellationToken cancellationToken)
  {
    context.ChangeTracker.Clear();
    bool member = await context.CampaignMembers.AnyAsync(entry => entry.CampaignId == campaignId && entry.UserId == user.UserId, cancellationToken);
    if (!member)
    {
      ExceptionDispatchInfo.Capture(failure).Throw();
    }

    throw new RuleViolationException("You are already a member of this campaign");
  }

  /// <summary>
  ///   Counts the players again inside the locked transaction; a full campaign rolls the join back and leaves the invite open
  /// </summary>
  private async Task EnsureRoomForPlayerAsync(Guid campaignId, CancellationToken cancellationToken)
  {
    int players = await context.CampaignMembers.CountAsync(entry => entry.CampaignId == campaignId, cancellationToken);
    if (players >= MaxPlayers)
    {
      throw new RuleViolationException("The campaign is full");
    }
  }

  /// <summary>
  ///   Re-checks everything that can change between opening the link and accepting; nothing is changed on a refusal
  /// </summary>
  private async Task EnsureCanJoinAsync(CampaignInvite invite, CancellationToken cancellationToken)
  {
    Campaign campaign = invite.Campaign!;
    EnsureOpen(invite.GetStatus(time.GetUtcNow().UtcDateTime));
    if (campaign.Status != CampaignStatusEnum.Active)
    {
      throw new RuleViolationException("The campaign is not active");
    }

    bool member = campaign.DmUserId == user.UserId
                  || await context.CampaignMembers.AnyAsync(entry => entry.CampaignId == campaign.Id && entry.UserId == user.UserId, cancellationToken);
    if (member)
    {
      throw new RuleViolationException("You are already a member of this campaign");
    }

    int players = await context.CampaignMembers.CountAsync(entry => entry.CampaignId == campaign.Id, cancellationToken);
    if (players >= MaxPlayers)
    {
      throw new RuleViolationException("The campaign is full");
    }
  }

  private static void EnsureOpen(InviteStatusEnum status)
  {
    string? problem = status switch
    {
      InviteStatusEnum.Used => "This invite was already used",
      InviteStatusEnum.Expired => "This invite has expired",
      InviteStatusEnum.Revoked => "This invite was revoked",
      _ => null,
    };
    if (problem != null)
    {
      throw new RuleViolationException(problem);
    }
  }

  /// <summary>
  ///   Marks the invite used with a conditional update, so of two people opening one link at once only one wins
  /// </summary>
  private async Task ClaimAsync(CampaignInvite invite, CancellationToken cancellationToken)
  {
    DateTime now = time.GetUtcNow().UtcDateTime;
    int claimed = await context.CampaignInvites
      .Where(entry => entry.Id == invite.Id && entry.UsedAt == null && entry.RevokedAt == null && entry.ExpiresAt > now)
      .ExecuteUpdateAsync(
        setters => setters
          .SetProperty(entry => entry.UsedAt, now)
          .SetProperty(entry => entry.UsedById, user.UserId),
        cancellationToken);
    if (claimed == 0)
    {
      throw new RuleViolationException("This invite was already used");
    }
  }

  private async Task<CampaignInvite> FindAsync(string token, CancellationToken cancellationToken)
  {
    string hash = InviteToken.Hash(token ?? string.Empty);
    return await context.CampaignInvites
             .Include(entry => entry.Campaign)
             .SingleOrDefaultAsync(entry => entry.TokenHash == hash, cancellationToken)
           ?? throw new CampaignNotFoundException("Invite not found");
  }

  #endregion
}
