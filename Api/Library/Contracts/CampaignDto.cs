using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Api.Contracts;

/// <summary>A campaign with the role of the signed in user; <c>Handover</c> is only set for the DM and the proposed player</summary>
public sealed record CampaignDto
(
  Guid Id,
  string Name,
  string Description,
  CampaignStatusEnum Status,
  CampaignRoleEnum Role,
  string DmName,
  int PlayerCount,
  DateTime CreatedAt,
  HandoverDto? Handover
);
