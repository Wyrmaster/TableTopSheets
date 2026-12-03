namespace TableTopSheets.Common.Enum.Campaign;

/// <summary>
///   Status of a campaign invite, derived from its used, revoked and expiry dates
/// </summary>
public enum InviteStatusEnum
{
  Open = 0,
  Used = 1,
  Expired = 2,
  Revoked = 3,
}
