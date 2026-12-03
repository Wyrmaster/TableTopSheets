namespace TableTopSheets.Persistence.Entity.Campaigns;

/// <summary>
///   Entry of the session log of a campaign; DM-only entries are never shown to players
/// </summary>
public class StoryEntry: BaseEntity
{
  #region Properties

  public Guid CampaignId { get; set; }

  public Campaign? Campaign { get; set; }

  public DateOnly Date { get; set; }

  public required string Title { get; set; }

  public string Text { get; set; } = string.Empty;

  public bool DmOnly { get; set; }

  public DateTime CreatedAt { get; set; }

  public DateTime UpdatedAt { get; set; }

  #endregion

  #region Navigation

  public ICollection<EntryNote> Notes { get; set; } = new List<EntryNote>();

  #endregion
}
