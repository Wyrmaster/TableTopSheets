using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   The DM or a player of a campaign with the characters they brought; <see cref="JoinedAt" /> is null for the DM
/// </summary>
public sealed record CampaignMemberInfo
(
  Guid UserId,
  string UserName,
  CampaignRoleEnum Role,
  DateTime? JoinedAt,
  IReadOnlyList<MemberCharacter> Characters
);
