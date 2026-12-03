using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Api.Contracts;

/// <summary>What an invite link shows; the names are only set while the invite is open</summary>
public sealed record InvitePreviewDto
(
  InviteStatusEnum Status,
  string? CampaignName,
  string? DmName
);
