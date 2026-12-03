using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   The session log of a campaign. Writing is for the DM, in Draft and Active campaigns
/// </summary>
public interface IStoryService
{
  /// <summary>
  ///   Entries newest first, with their notes (and the note authors); players never get DM-only entries
  /// </summary>
  Task<IReadOnlyList<StoryEntry>> ListAsync(Guid campaignId, CancellationToken cancellationToken = default);

  Task<StoryEntry> CreateAsync(Guid campaignId, StoryEntryInput input, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Changes an entry, including marking it DM-only or not
  /// </summary>
  Task<StoryEntry> UpdateAsync(Guid campaignId, Guid entryId, StoryEntryUpdate update, CancellationToken cancellationToken = default);

  Task DeleteAsync(Guid campaignId, Guid entryId, CancellationToken cancellationToken = default);
}
