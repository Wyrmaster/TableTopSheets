using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   A new invite with its token; the token exists only here, the database keeps its hash
/// </summary>
public sealed record CreatedInvite(CampaignInvite Invite, string Token);
