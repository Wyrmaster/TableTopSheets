using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Campaigns of the current user and their lifecycle (Draft, Active, Archived)
/// </summary>
public interface ICampaignService
{
  /// <summary>
  ///   Campaigns the user is DM or player of
  /// </summary>
  Task<IReadOnlyList<CampaignListItem>> ListAsync(CancellationToken cancellationToken = default);

  /// <summary>
  ///   Creates a Draft campaign; the current user is its DM
  /// </summary>
  Task<Campaign> CreateAsync(string name, string? description, CancellationToken cancellationToken = default);

  Task<CampaignDetails> GetAsync(Guid campaignId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Changes name and description (DM only, not while archived)
  /// </summary>
  Task<Campaign> UpdateAsync(Guid campaignId, CampaignUpdate update, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Draft to Active
  /// </summary>
  Task<Campaign> StartAsync(Guid campaignId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Active to Archived; revokes the open invites and withdraws a pending handover proposal
  /// </summary>
  Task<Campaign> ArchiveAsync(Guid campaignId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Archived to Active; revoked invites stay revoked
  /// </summary>
  Task<Campaign> ReactivateAsync(Guid campaignId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Permanently deletes an archived campaign with everything in it (DM only); characters stay
  /// </summary>
  Task DeleteAsync(Guid campaignId, CancellationToken cancellationToken = default);
}
