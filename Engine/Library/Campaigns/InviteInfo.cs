using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Row of the DM's invite list; no token, only status, dates and a short label
/// </summary>
public sealed record InviteInfo(CampaignInvite Invite, InviteStatusEnum Status);
