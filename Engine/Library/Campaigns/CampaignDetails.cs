using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   A campaign with the role of the current user; <see cref="Handover" /> is only set for the DM and for the player
///   the DM role is offered to
/// </summary>
public sealed record CampaignDetails
(
  Campaign Campaign,
  CampaignRoleEnum Role,
  string DmName,
  int PlayerCount,
  HandoverInfo? Handover
);
