namespace TableTopSheets.Api.Contracts;

/// <summary>A new invite; <c>Path</c> (<c>/invite/{token}</c>) is shown only now, the UI adds the origin</summary>
public sealed record CreatedInviteDto(InviteDto Invite, string Path);
