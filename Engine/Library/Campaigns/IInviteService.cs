using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Single-use invite links of a campaign
/// </summary>
public interface IInviteService
{
  /// <summary>
  ///   Creates an invite that expires after 1, 7 or 30 days (DM only, Active campaigns only, and only while members and
  ///   open invites together stay below the player limit)
  /// </summary>
  Task<CreatedInvite> CreateAsync(Guid campaignId, int days, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Invites of the campaign, newest first (DM only)
  /// </summary>
  Task<IReadOnlyList<InviteInfo>> ListAsync(Guid campaignId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Revokes an open invite (DM only)
  /// </summary>
  Task RevokeAsync(Guid campaignId, Guid inviteId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Shows what the token leads to; an unknown token is reported as not found
  /// </summary>
  Task<InvitePreview> PreviewAsync(string token, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Makes the current user a player of the campaign, optionally with one of their characters, and uses up the
  ///   invite. A user who is a member already, or a full campaign, leaves the invite unused
  /// </summary>
  Task<Campaign> AcceptAsync(string token, Guid? characterId = null, CancellationToken cancellationToken = default);
}
