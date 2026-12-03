namespace TableTopSheets.Api.Contracts;

/// <summary>Changes of a campaign; missing values stay</summary>
public sealed record UpdateCampaignDto(string? Name = null, string? Description = null);
