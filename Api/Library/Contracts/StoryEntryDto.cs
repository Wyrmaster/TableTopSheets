namespace TableTopSheets.Api.Contracts;

/// <summary>Story entry with its notes; players never get DM-only entries</summary>
public sealed record StoryEntryDto
(
  Guid Id,
  DateOnly Date,
  string Title,
  string Text,
  bool DmOnly,
  DateTime CreatedAt,
  DateTime UpdatedAt,
  IReadOnlyList<EntryNoteDto> Notes
);
