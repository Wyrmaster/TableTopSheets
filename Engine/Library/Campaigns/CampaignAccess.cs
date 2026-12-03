using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   A campaign (tracked) and the role the current user has in it right now
/// </summary>
public sealed record CampaignAccess(Campaign Campaign, CampaignRoleEnum Role, Guid UserId)
{
  /// <summary>
  ///   True when the user is the DM of the campaign
  /// </summary>
  public bool IsDm => this.Role == CampaignRoleEnum.Dm;
}
