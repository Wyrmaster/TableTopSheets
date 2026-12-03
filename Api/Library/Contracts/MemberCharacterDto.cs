namespace TableTopSheets.Api.Contracts;

/// <summary>A character in a campaign as other members see it: name, classes and level only</summary>
public sealed record MemberCharacterDto
(
  Guid Id,
  string Name,
  int Level,
  IReadOnlyList<MemberCharacterClassDto> Classes
);
