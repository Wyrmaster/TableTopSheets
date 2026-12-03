using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Persistence.Entity.Users;

namespace TableTopSheets.Persistence.Entity.Campaigns;

/// <summary>
///   A group run by one Dungeon Master (<see cref="DmUserId" />); the players are <see cref="Members" />
/// </summary>
public class Campaign: BaseEntity
{
  #region Properties

  public required string Name { get; set; }

  public string Description { get; set; } = string.Empty;

  public CampaignStatusEnum Status { get; set; } = CampaignStatusEnum.Draft;

  public Guid DmUserId { get; set; }

  public User? Dm { get; set; }

  public DateTime CreatedAt { get; set; }

  #endregion

  #region Navigation

  /// <summary>
  ///   The players; the DM is not a member row
  /// </summary>
  public ICollection<CampaignMember> Members { get; set; } = new List<CampaignMember>();

  public ICollection<CampaignCharacter> Characters { get; set; } = new List<CampaignCharacter>();

  public ICollection<StoryEntry> Entries { get; set; } = new List<StoryEntry>();

  public ICollection<PrivateNote> PrivateNotes { get; set; } = new List<PrivateNote>();

  public ICollection<CampaignInvite> Invites { get; set; } = new List<CampaignInvite>();

  public HandoverProposal? Proposal { get; set; }

  #endregion
}
