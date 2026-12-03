namespace TableTopSheets.Api.Contracts;

/// <summary>Pending offer of the DM role</summary>
public sealed record HandoverDto
(
  Guid ToUserId,
  string ToUserName,
  DateTime CreatedAt
);
