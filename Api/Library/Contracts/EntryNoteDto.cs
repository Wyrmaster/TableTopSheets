namespace TableTopSheets.Api.Contracts;

/// <summary>Note on a story entry; the author is shown by id and name only</summary>
public sealed record EntryNoteDto
(
  Guid Id,
  Guid AuthorId,
  string AuthorName,
  string Text,
  DateTime CreatedAt,
  DateTime UpdatedAt
);
