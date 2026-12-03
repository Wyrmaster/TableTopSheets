using TableTopSheets.Persistence.Entity.Users;

namespace TableTopSheets.Persistence.Entity.Campaigns;

/// <summary>
///   Pending offer of the DM role to a player; at most one per campaign, deleted when answered or withdrawn
/// </summary>
public class HandoverProposal: BaseEntity
{
  #region Properties

  public Guid CampaignId { get; set; }

  public Campaign? Campaign { get; set; }

  public Guid ToUserId { get; set; }

  public User? ToUser { get; set; }

  public DateTime CreatedAt { get; set; }

  #endregion
}
