using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Row of the campaign list; <see cref="HandoverOffered" /> is true when the current user is offered the DM role
/// </summary>
public sealed record CampaignListItem
(
  Campaign Campaign,
  CampaignRoleEnum Role,
  string DmName,
  int PlayerCount,
  bool HandoverOffered
);
