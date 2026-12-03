namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   The current user is a member of the campaign but isn't allowed to do this
/// </summary>
public sealed class CampaignForbiddenException(string message): Exception(message)
{
}
