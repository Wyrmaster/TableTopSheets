using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Persistence.Entity.Campaigns;

/// <summary>
///   Single-use invite link of a campaign; only the SHA-256 of the token is stored, so the database cannot leak working
///   links. <see cref="CreatedById" /> and <see cref="UsedById" /> are plain ids, so the history survives deleted users
/// </summary>
public class CampaignInvite: BaseEntity
{
  #region Properties

  public Guid CampaignId { get; set; }

  public Campaign? Campaign { get; set; }

  /// <summary>
  ///   SHA-256 (hex) of the token
  /// </summary>
  public required string TokenHash { get; set; }

  public Guid CreatedById { get; set; }

  public DateTime CreatedAt { get; set; }

  public DateTime ExpiresAt { get; set; }

  public DateTime? RevokedAt { get; set; }

  public DateTime? UsedAt { get; set; }

  public Guid? UsedById { get; set; }

  /// <summary>
  ///   Short label that tells invites apart in the DM's list (the start of the hash, not of the token)
  /// </summary>
  public string Label => this.TokenHash.Length > 6 ? this.TokenHash[..6] : this.TokenHash;

  #endregion

  #region Methods

  /// <summary>
  ///   Status at the given time; used wins over revoked, revoked over expired
  /// </summary>
  public InviteStatusEnum GetStatus(DateTime now)
  {
    if (this.UsedAt != null)
    {
      return InviteStatusEnum.Used;
    }

    if (this.RevokedAt != null)
    {
      return InviteStatusEnum.Revoked;
    }

    return this.ExpiresAt <= now ? InviteStatusEnum.Expired : InviteStatusEnum.Open;
  }

  #endregion
}
