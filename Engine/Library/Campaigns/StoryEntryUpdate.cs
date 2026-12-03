namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Changes of a story entry; null leaves a value as it is
/// </summary>
public sealed record StoryEntryUpdate(string? Title = null, string? Text = null, DateOnly? Date = null, bool? DmOnly = null);
