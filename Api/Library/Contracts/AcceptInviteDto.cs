namespace TableTopSheets.Api.Contracts;

/// <summary>Accept an invite, optionally with one of the user's characters</summary>
public sealed record AcceptInviteDto(Guid? CharacterId = null);
