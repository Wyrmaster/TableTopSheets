using Microsoft.EntityFrameworkCore;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <inheritdoc />
public sealed class CampaignService(TableTopSheetsContext context, ICampaignAccess access, ICurrentUser user, TimeProvider time): ICampaignService
{
  #region Constants

  private static readonly IReadOnlyDictionary<CampaignStatusEnum, CampaignStatusEnum> Transitions = new Dictionary<CampaignStatusEnum, CampaignStatusEnum>
  {
    [CampaignStatusEnum.Draft] = CampaignStatusEnum.Active,
    [CampaignStatusEnum.Active] = CampaignStatusEnum.Archived,
    [CampaignStatusEnum.Archived] = CampaignStatusEnum.Active,
  };

  #endregion

  #region Reading

  /// <inheritdoc />
  public async Task<IReadOnlyList<CampaignListItem>> ListAsync(CancellationToken cancellationToken = default)
  {
    Guid me = user.UserId;
    var rows = await context.Campaigns
      .AsNoTracking()
      .Where(entry => entry.DmUserId == me || entry.Members.Any(member => member.UserId == me))
      .OrderBy(entry => entry.Name)
      .Select(entry => new
      {
        Campaign = entry,
        DmName = entry.Dm!.UserName,
        PlayerCount = entry.Members.Count,
        Offered = entry.Proposal != null && entry.Proposal.ToUserId == me,
      })
      .ToListAsync(cancellationToken);
    return rows
      .Select(row => new CampaignListItem(
        row.Campaign,
        row.Campaign.DmUserId == me ? CampaignRoleEnum.Dm : CampaignRoleEnum.Player,
        row.DmName,
        row.PlayerCount,
        row.Offered))
      .ToList();
  }

  /// <inheritdoc />
  public async Task<CampaignDetails> GetAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    string dmName = await context.Users
      .Where(entry => entry.Id == found.Campaign.DmUserId)
      .Select(entry => entry.UserName)
      .SingleAsync(cancellationToken);
    int players = await context.CampaignMembers.CountAsync(entry => entry.CampaignId == campaignId, cancellationToken);
    return new CampaignDetails(found.Campaign, found.Role, dmName, players, await this.LoadHandoverAsync(found, cancellationToken));
  }

  private async Task<HandoverInfo?> LoadHandoverAsync(CampaignAccess found, CancellationToken cancellationToken)
  {
    HandoverInfo? proposal = await context.HandoverProposals
      .Where(entry => entry.CampaignId == found.Campaign.Id)
      .Select(entry => new HandoverInfo(entry.ToUserId, entry.ToUser!.UserName, entry.CreatedAt))
      .SingleOrDefaultAsync(cancellationToken);
    return proposal != null && (found.IsDm || proposal.ToUserId == found.UserId) ? proposal : null;
  }

  #endregion

  #region Changing

  /// <inheritdoc />
  public async Task<Campaign> CreateAsync(string name, string? description, CancellationToken cancellationToken = default)
  {
    Campaign campaign = new()
    {
      Id = Guid.NewGuid(),
      Name = RequiredText.Require(name, "Name"),
      Description = description?.Trim() ?? string.Empty,
      Status = CampaignStatusEnum.Draft,
      DmUserId = user.UserId,
      CreatedAt = time.GetUtcNow().UtcDateTime,
    };
    context.Campaigns.Add(campaign);
    await context.SaveChangesAsync(cancellationToken);
    return campaign;
  }

  /// <inheritdoc />
  public async Task<Campaign> UpdateAsync(Guid campaignId, CampaignUpdate update, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireDmAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    if (update.Name != null)
    {
      found.Campaign.Name = RequiredText.Require(update.Name, "Name");
    }

    if (update.Description != null)
    {
      found.Campaign.Description = update.Description.Trim();
    }

    await context.SaveChangesAsync(cancellationToken);
    return found.Campaign;
  }

  #endregion

  #region Lifecycle

  /// <inheritdoc />
  public Task<Campaign> StartAsync(Guid campaignId, CancellationToken cancellationToken = default)
    => this.TransitionAsync(campaignId, CampaignStatusEnum.Draft, cancellationToken);

  /// <inheritdoc />
  public Task<Campaign> ArchiveAsync(Guid campaignId, CancellationToken cancellationToken = default)
    => this.TransitionAsync(campaignId, CampaignStatusEnum.Active, cancellationToken);

  /// <inheritdoc />
  public Task<Campaign> ReactivateAsync(Guid campaignId, CancellationToken cancellationToken = default)
    => this.TransitionAsync(campaignId, CampaignStatusEnum.Archived, cancellationToken);

  private async Task<Campaign> TransitionAsync(Guid campaignId, CampaignStatusEnum from, CancellationToken cancellationToken)
  {
    CampaignAccess found = await access.RequireDmAsync(campaignId, cancellationToken);
    Campaign campaign = found.Campaign;
    if (campaign.Status != from)
    {
      throw new RuleViolationException($"The campaign is {campaign.Status}, not {from}");
    }

    campaign.Status = Transitions[from];
    if (campaign.Status == CampaignStatusEnum.Archived)
    {
      await InviteRevocation.RevokeOpenAsync(context, campaign.Id, time.GetUtcNow().UtcDateTime, cancellationToken);
      context.HandoverProposals.RemoveRange(await context.HandoverProposals
        .Where(entry => entry.CampaignId == campaign.Id)
        .ToListAsync(cancellationToken));
    }

    await context.SaveChangesAsync(cancellationToken);
    return campaign;
  }

  /// <inheritdoc />
  public async Task DeleteAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireDmAsync(campaignId, cancellationToken);
    if (found.Campaign.Status != CampaignStatusEnum.Archived)
    {
      throw new RuleViolationException("Only an archived campaign can be deleted");
    }

    context.Campaigns.Remove(found.Campaign);
    await context.SaveChangesAsync(cancellationToken);
  }

  #endregion
}
