namespace TableTopSheets.Api.Contracts;

/// <summary>New campaign; the creator is its DM</summary>
public sealed record CreateCampaignDto(string Name, string? Description = null);
