namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   The single place that decides who may do what in a campaign. The role is looked up on every call, never remembered
/// </summary>
public interface ICampaignAccess
{
  /// <summary>
  ///   Campaign of which the current user is DM or player
  /// </summary>
  /// <exception cref="CampaignNotFoundException">The campaign doesn't exist or the user isn't a member</exception>
  Task<CampaignAccess> RequireMemberAsync(Guid campaignId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Campaign of which the current user is DM
  /// </summary>
  /// <exception cref="CampaignNotFoundException">The campaign doesn't exist or the user isn't a member</exception>
  /// <exception cref="CampaignForbiddenException">The user is a player</exception>
  Task<CampaignAccess> RequireDmAsync(Guid campaignId, CancellationToken cancellationToken = default);

  /// <summary>
  ///   Refuses writes to an archived campaign
  /// </summary>
  /// <exception cref="Services.RuleViolationException">The campaign is archived</exception>
  void RequireWritable(CampaignAccess access);
}
