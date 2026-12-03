namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Deleting the account of the current user
/// </summary>
public interface IAccountService
{
  /// <summary>
  ///   Deletes the user with their characters, memberships and notes. Refused while the user is DM of a campaign (a
  ///   pending handover doesn't change that); the message lists those campaigns
  /// </summary>
  Task DeleteAsync(CancellationToken cancellationToken = default);
}
