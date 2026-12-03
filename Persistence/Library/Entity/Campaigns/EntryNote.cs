using TableTopSheets.Persistence.Entity.Users;

namespace TableTopSheets.Persistence.Entity.Campaigns;

/// <summary>
///   Note of a member on a story entry, visible to everyone who sees the entry
/// </summary>
public class EntryNote: BaseEntity
{
  #region Properties

  public Guid StoryEntryId { get; set; }

  public StoryEntry? StoryEntry { get; set; }

  public Guid AuthorId { get; set; }

  public User? Author { get; set; }

  public string Text { get; set; } = string.Empty;

  public DateTime CreatedAt { get; set; }

  public DateTime UpdatedAt { get; set; }

  #endregion
}
