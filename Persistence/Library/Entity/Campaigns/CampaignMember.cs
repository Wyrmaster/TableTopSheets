using TableTopSheets.Persistence.Entity.Users;

namespace TableTopSheets.Persistence.Entity.Campaigns;

/// <summary>
///   A player of a campaign (the DM is <see cref="Campaign.DmUserId" />)
/// </summary>
public class CampaignMember: BaseEntity
{
  #region Properties

  public Guid CampaignId { get; set; }

  public Campaign? Campaign { get; set; }

  public Guid UserId { get; set; }

  public User? User { get; set; }

  public DateTime JoinedAt { get; set; }

  #endregion
}
