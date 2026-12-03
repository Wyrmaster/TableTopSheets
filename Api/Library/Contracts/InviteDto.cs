using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Api.Contracts;

/// <summary>Invite in the DM's list: status, dates and a short label, never the link</summary>
public sealed record InviteDto
(
  Guid Id,
  InviteStatusEnum Status,
  DateTime CreatedAt,
  DateTime ExpiresAt,
  string Label
);
