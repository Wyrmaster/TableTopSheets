namespace TableTopSheets.Common.Enum.Campaign;

/// <summary>
///   Lifecycle of a campaign: Draft (setup) to Active (play) to Archived (read-only) and back to Active
/// </summary>
public enum CampaignStatusEnum
{
  Draft = 0,
  Active = 1,
  Archived = 2,
}
