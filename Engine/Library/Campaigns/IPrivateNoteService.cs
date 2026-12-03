using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Notes only their author sees. Every query is filtered on the current user, the DM included
/// </summary>
public interface IPrivateNoteService
{
  /// <summary>
  ///   Own notes, newest first; readable while the campaign is archived
  /// </summary>
  Task<IReadOnlyList<PrivateNote>> ListAsync(Guid campaignId, CancellationToken cancellationToken = default);

  Task<PrivateNote> AddAsync(Guid campaignId, string text, CancellationToken cancellationToken = default);

  Task<PrivateNote> EditAsync(Guid campaignId, Guid noteId, string text, CancellationToken cancellationToken = default);

  Task DeleteAsync(Guid campaignId, Guid noteId, CancellationToken cancellationToken = default);
}
