namespace TableTopSheets.Api.Contracts;

/// <summary>Private note; only its author ever receives it</summary>
public sealed record PrivateNoteDto
(
  Guid Id,
  string Text,
  DateTime CreatedAt,
  DateTime UpdatedAt
);
