namespace TableTopSheets.Api.Contracts;

/// <summary>New story entry; the date defaults to today</summary>
public sealed record CreateStoryEntryDto
(
  string Title,
  string? Text = null,
  DateOnly? Date = null,
  bool DmOnly = false
);
