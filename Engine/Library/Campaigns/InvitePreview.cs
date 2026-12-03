using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   What an invite link shows: the status, and the campaign and DM name only while the invite is open
/// </summary>
public sealed record InvitePreview(InviteStatusEnum Status, string? CampaignName, string? DmName);
