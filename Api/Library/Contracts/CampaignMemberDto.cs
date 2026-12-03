using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Api.Contracts;

/// <summary>The DM or a player with their characters; <c>JoinedAt</c> is null for the DM</summary>
public sealed record CampaignMemberDto
(
  Guid UserId,
  string UserName,
  CampaignRoleEnum Role,
  DateTime? JoinedAt,
  IReadOnlyList<MemberCharacterDto> Characters
);
