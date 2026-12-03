namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Changes of a campaign; null leaves a value as it is
/// </summary>
public sealed record CampaignUpdate(string? Name = null, string? Description = null);
