using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Api.Contracts;

/// <summary>Row of the campaign list; <c>HandoverOffered</c> is true when the DM role is offered to the signed in user</summary>
public sealed record CampaignSummaryDto
(
  Guid Id,
  string Name,
  CampaignStatusEnum Status,
  CampaignRoleEnum Role,
  string DmName,
  int PlayerCount,
  bool HandoverOffered
);
