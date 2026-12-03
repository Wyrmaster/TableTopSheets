namespace TableTopSheets.Api.Contracts;

/// <summary>New invite; it lasts 1, 7 (default) or 30 days</summary>
public sealed record CreateInviteDto(int Days = 7);
