using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Members of a campaign and the characters they brought. Characters always stay owned by their player
/// </summary>
public interface IMemberService
{
  /// <summary>
  ///   The DM first, then the players, each with their characters
  /// </summary>
  Task<IReadOnlyList<CampaignMemberInfo>> ListAsync(Guid campaignId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Attaches an own character (members only, DM included; not while archived)
  /// </summary>
  Task AttachAsync(Guid campaignId, Guid characterId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Detaches an own character; detaching one that is not attached does nothing
  /// </summary>
  Task DetachAsync(Guid campaignId, Guid characterId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   The current player leaves; their campaign characters are unlinked (not deleted), their private notes deleted and
  ///   a handover offered to them withdrawn. The DM cannot leave
  /// </summary>
  Task LeaveAsync(Guid campaignId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   The DM removes a player, with the same effects as leaving
  /// </summary>
  Task RemoveAsync(Guid campaignId, Guid userId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Campaigns an own character is part of
  /// </summary>
  Task<IReadOnlyList<Campaign>> CampaignsOfCharacterAsync(Guid characterId, CancellationToken cancellationToken = default);
}
