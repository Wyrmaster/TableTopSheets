using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Api.Contracts;

/// <summary>Campaign a character is part of</summary>
public sealed record CharacterCampaignDto
(
  Guid Id,
  string Name,
  CampaignStatusEnum Status
);
