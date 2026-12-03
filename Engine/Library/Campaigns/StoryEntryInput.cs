namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   New story entry; the date defaults to today
/// </summary>
public sealed record StoryEntryInput(string Title, string? Text = null, DateOnly? Date = null, bool DmOnly = false);
