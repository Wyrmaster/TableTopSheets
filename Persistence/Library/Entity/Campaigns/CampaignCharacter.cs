using TableTopSheets.Persistence.Entity.Characters;

namespace TableTopSheets.Persistence.Entity.Campaigns;

/// <summary>
///   Link of a character to a campaign; the character itself stays untouched and owned by its player
/// </summary>
public class CampaignCharacter: BaseEntity
{
  #region Properties

  public Guid CampaignId { get; set; }

  public Campaign? Campaign { get; set; }

  public Guid CharacterId { get; set; }

  public Character? Character { get; set; }

  #endregion
}
