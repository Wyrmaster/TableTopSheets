namespace TableTopSheets.Api.Contracts;

/// <summary>Changes of a story entry; missing values stay</summary>
public sealed record UpdateStoryEntryDto
(
  string? Title = null,
  string? Text = null,
  DateOnly? Date = null,
  bool? DmOnly = null
);
