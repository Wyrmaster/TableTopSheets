using Microsoft.EntityFrameworkCore;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <inheritdoc />
public sealed class CampaignAccessService(TableTopSheetsContext context, ICurrentUser user): ICampaignAccess
{
  #region ICampaignAccess

  /// <inheritdoc />
  public async Task<CampaignAccess> RequireMemberAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    Campaign campaign = await context.Campaigns.SingleOrDefaultAsync(entry => entry.Id == campaignId, cancellationToken)
                        ?? throw new CampaignNotFoundException();
    if (campaign.DmUserId == user.UserId)
    {
      return new CampaignAccess(campaign, CampaignRoleEnum.Dm, user.UserId);
    }

    bool isPlayer = await context.CampaignMembers
      .AnyAsync(entry => entry.CampaignId == campaignId && entry.UserId == user.UserId, cancellationToken);
    return isPlayer
      ? new CampaignAccess(campaign, CampaignRoleEnum.Player, user.UserId)
      : throw new CampaignNotFoundException();
  }

  /// <inheritdoc />
  public async Task<CampaignAccess> RequireDmAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    CampaignAccess access = await this.RequireMemberAsync(campaignId, cancellationToken);
    return access.IsDm ? access : throw new CampaignForbiddenException("Only the DM can do this");
  }

  /// <inheritdoc />
  public void RequireWritable(CampaignAccess access)
  {
    if (access.Campaign.Status == CampaignStatusEnum.Archived)
    {
      throw new RuleViolationException("The campaign is archived");
    }
  }

  #endregion
}
