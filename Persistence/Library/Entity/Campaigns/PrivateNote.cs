using TableTopSheets.Persistence.Entity.Users;

namespace TableTopSheets.Persistence.Entity.Campaigns;

/// <summary>
///   Note only its author can see, in one campaign
/// </summary>
public class PrivateNote: BaseEntity
{
  #region Properties

  public Guid CampaignId { get; set; }

  public Campaign? Campaign { get; set; }

  public Guid AuthorId { get; set; }

  public User? Author { get; set; }

  public string Text { get; set; } = string.Empty;

  public DateTime CreatedAt { get; set; }

  public DateTime UpdatedAt { get; set; }

  #endregion
}
