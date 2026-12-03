using System.Runtime.ExceptionServices;
using Microsoft.EntityFrameworkCore;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <inheritdoc />
public sealed class MemberService(TableTopSheetsContext context, ICampaignAccess access, ICurrentUser user): IMemberService
{
  #region Reading

  /// <inheritdoc />
  public async Task<IReadOnlyList<CampaignMemberInfo>> ListAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    var dm = await context.Users
      .AsNoTracking()
      .Where(entry => entry.Id == found.Campaign.DmUserId)
      .Select(entry => new { entry.Id, entry.UserName })
      .SingleAsync(cancellationToken);
    var players = await context.CampaignMembers
      .AsNoTracking()
      .Where(entry => entry.CampaignId == campaignId)
      .OrderBy(entry => entry.JoinedAt)
      .Select(entry => new { entry.UserId, entry.User!.UserName, entry.JoinedAt })
      .ToListAsync(cancellationToken);
    ILookup<Guid, MemberCharacter> characters = await this.LoadCharactersAsync(campaignId, cancellationToken);

    List<CampaignMemberInfo> result =
    [
      new(dm.Id, dm.UserName, CampaignRoleEnum.Dm, null, characters[dm.Id].ToList()),
    ];
    result.AddRange(players.Select(player => new CampaignMemberInfo(
      player.UserId,
      player.UserName,
      CampaignRoleEnum.Player,
      player.JoinedAt,
      characters[player.UserId].ToList())));
    return result;
  }

  private async Task<ILookup<Guid, MemberCharacter>> LoadCharactersAsync(Guid campaignId, CancellationToken cancellationToken)
  {
    var rows = await context.CampaignCharacters
      .AsNoTracking()
      .Where(entry => entry.CampaignId == campaignId)
      .OrderBy(entry => entry.Character!.Name)
      .Select(entry => new
      {
        entry.Character!.OwnerId,
        entry.Character.Id,
        entry.Character.Name,
        ClassNames = entry.Character.Levels.Select(level => level.Class!.Name).ToList(),
      })
      .ToListAsync(cancellationToken);
    return rows.ToLookup(
      row => row.OwnerId,
      row => new MemberCharacter(
        row.Id,
        row.Name,
        row.ClassNames.Count,
        row.ClassNames
          .GroupBy(name => name)
          .Select(group => new MemberCharacterClass(group.Key, group.Count()))
          .ToList()));
  }

  /// <inheritdoc />
  public async Task<IReadOnlyList<Campaign>> CampaignsOfCharacterAsync(Guid characterId, CancellationToken cancellationToken = default)
  {
    await this.RequireOwnCharacterAsync(characterId, cancellationToken);
    return await context.CampaignCharacters
      .AsNoTracking()
      .Where(entry => entry.CharacterId == characterId)
      .Select(entry => entry.Campaign!)
      .OrderBy(entry => entry.Name)
      .ToListAsync(cancellationToken);
  }

  #endregion

  #region Characters

  /// <inheritdoc />
  public async Task AttachAsync(Guid campaignId, Guid characterId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    await this.RequireOwnCharacterAsync(characterId, cancellationToken);
    if (await context.CampaignCharacters.AnyAsync(entry => entry.CampaignId == campaignId && entry.CharacterId == characterId, cancellationToken))
    {
      return;
    }

    context.CampaignCharacters.Add(new CampaignCharacter { Id = Guid.NewGuid(), CampaignId = campaignId, CharacterId = characterId });
    try
    {
      await context.SaveChangesAsync(cancellationToken);
    }
    catch (DbUpdateException exception)
    {
      await this.ResolveAttachFailureAsync(campaignId, characterId, exception, cancellationToken);
    }
  }

  /// <summary>
  ///   A failed attach is a no-op when a parallel request attached the character first (unique index) and "not found" when
  ///   the campaign or the character is gone (foreign key); anything else is rethrown unchanged
  /// </summary>
  private async Task ResolveAttachFailureAsync(Guid campaignId, Guid characterId, DbUpdateException failure, CancellationToken cancellationToken)
  {
    context.ChangeTracker.Clear();
    if (await context.CampaignCharacters.AnyAsync(entry => entry.CampaignId == campaignId && entry.CharacterId == characterId, cancellationToken))
    {
      return;
    }

    bool targetsExist = await context.Campaigns.AnyAsync(entry => entry.Id == campaignId, cancellationToken)
                        && await context.Characters.AnyAsync(entry => entry.Id == characterId, cancellationToken);
    if (targetsExist)
    {
      ExceptionDispatchInfo.Capture(failure).Throw();
    }

    throw new CampaignNotFoundException("Campaign or character not found", failure);
  }

  /// <inheritdoc />
  public async Task DetachAsync(Guid campaignId, Guid characterId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    await this.RequireOwnCharacterAsync(characterId, cancellationToken);
    await context.CampaignCharacters
      .Where(entry => entry.CampaignId == campaignId && entry.CharacterId == characterId)
      .ExecuteDeleteAsync(cancellationToken);
  }

  private async Task RequireOwnCharacterAsync(Guid characterId, CancellationToken cancellationToken)
  {
    if (!await context.Characters.AnyAsync(entry => entry.Id == characterId && entry.OwnerId == user.UserId, cancellationToken))
    {
      throw new CharacterNotFoundException(characterId);
    }
  }

  #endregion

  #region Leaving

  /// <inheritdoc />
  public async Task LeaveAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    if (found.IsDm)
    {
      throw new RuleViolationException("The DM cannot leave the campaign; hand the DM role over first");
    }

    access.RequireWritable(found);
    await this.RemovePlayerAsync(campaignId, user.UserId, cancellationToken);
  }

  /// <inheritdoc />
  public async Task RemoveAsync(Guid campaignId, Guid userId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireDmAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    await this.RemovePlayerAsync(campaignId, userId, cancellationToken);
  }

  private async Task RemovePlayerAsync(Guid campaignId, Guid userId, CancellationToken cancellationToken)
  {
    CampaignMember member = await context.CampaignMembers
                              .SingleOrDefaultAsync(entry => entry.CampaignId == campaignId && entry.UserId == userId, cancellationToken)
                            ?? throw new CampaignNotFoundException("Player not found");
    context.CampaignMembers.Remove(member);
    context.CampaignCharacters.RemoveRange(await context.CampaignCharacters
      .Where(entry => entry.CampaignId == campaignId && entry.Character!.OwnerId == userId)
      .ToListAsync(cancellationToken));
    context.PrivateNotes.RemoveRange(await context.PrivateNotes
      .Where(entry => entry.CampaignId == campaignId && entry.AuthorId == userId)
      .ToListAsync(cancellationToken));
    context.HandoverProposals.RemoveRange(await context.HandoverProposals
      .Where(entry => entry.CampaignId == campaignId && entry.ToUserId == userId)
      .ToListAsync(cancellationToken));
    await context.SaveChangesAsync(cancellationToken);
  }

  #endregion
}
