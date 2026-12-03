namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   The campaign, or something in it, doesn't exist or isn't visible to the current user; the message is the same for
///   both, so the existence of a campaign is not revealed to non-members
/// </summary>
public sealed class CampaignNotFoundException(string message = CampaignNotFoundException.DefaultMessage, Exception? inner = null)
  : Exception(message, inner)
{
  #region Constants

  public const string DefaultMessage = "Campaign not found";

  #endregion
}
