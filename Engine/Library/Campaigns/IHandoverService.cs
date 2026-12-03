namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Handing the DM role to a player. One proposal per campaign is pending at most
/// </summary>
public interface IHandoverService
{
  /// <summary>
  ///   The DM offers the DM role to a player of the campaign (not to themselves, not while archived)
  /// </summary>
  Task ProposeAsync(Guid campaignId, Guid toUserId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   The DM withdraws the pending proposal
  /// </summary>
  Task WithdrawAsync(Guid campaignId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   The proposed player becomes DM and the old DM a player; open invites are revoked and the proposal is gone, all in
  ///   one save
  /// </summary>
  Task AcceptAsync(Guid campaignId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   The proposed player declines
  /// </summary>
  Task DeclineAsync(Guid campaignId, CancellationToken cancellationToken = default);
}
