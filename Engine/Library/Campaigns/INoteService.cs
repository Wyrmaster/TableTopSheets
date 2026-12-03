using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Notes of members on the story entries they can see
/// </summary>
public interface INoteService
{
  /// <summary>
  ///   Adds a note of the current user to an entry (not while archived)
  /// </summary>
  Task<EntryNote> AddAsync(Guid campaignId, Guid entryId, string text, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Edits a note; only its author can, the DM included
  /// </summary>
  Task<EntryNote> EditAsync(Guid campaignId, Guid noteId, string text, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Deletes a note; its author can, and the DM can delete any
  /// </summary>
  Task DeleteAsync(Guid campaignId, Guid noteId, CancellationToken cancellationToken = default);
}
