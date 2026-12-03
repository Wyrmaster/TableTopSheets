using Microsoft.EntityFrameworkCore;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Voids the invites of a campaign (archiving, handover); the changes are tracked and saved by the caller
/// </summary>
internal static class InviteRevocation
{
  public static async Task RevokeOpenAsync(TableTopSheetsContext context, Guid campaignId, DateTime now, CancellationToken cancellationToken)
  {
    List<CampaignInvite> open = await context.CampaignInvites
      .Where(entry => entry.CampaignId == campaignId && entry.UsedAt == null && entry.RevokedAt == null && entry.ExpiresAt > now)
      .ToListAsync(cancellationToken);
    foreach (CampaignInvite invite in open)
    {
      invite.RevokedAt = now;
    }
  }
}
