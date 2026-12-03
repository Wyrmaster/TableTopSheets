using TableTopSheets.Api.Contracts;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Api.Mapping;

/// <summary>
///   Maps campaign data to DTOs. Every DTO is built field by field, so nothing of the entities that must not leave the
///   server (user e-mail and password hash, the hash of an invite token) can reach a response by accident
/// </summary>
public static class CampaignMapper
{
  #region Methods

  public static CampaignSummaryDto Summary(CampaignListItem item)
    => new(item.Campaign.Id, item.Campaign.Name, item.Campaign.Status, item.Role, item.DmName, item.PlayerCount, item.HandoverOffered);

  public static CampaignDto Campaign(CampaignDetails details)
    => new(
      details.Campaign.Id,
      details.Campaign.Name,
      details.Campaign.Description,
      details.Campaign.Status,
      details.Role,
      details.DmName,
      details.PlayerCount,
      details.Campaign.CreatedAt,
      details.Handover == null ? null : Handover(details.Handover));

  public static HandoverDto Handover(HandoverInfo info) => new(info.ToUserId, info.ToUserName, info.CreatedAt);

  public static StoryEntryDto Entry(StoryEntry entry)
    => new(
      entry.Id,
      entry.Date,
      entry.Title,
      entry.Text,
      entry.DmOnly,
      entry.CreatedAt,
      entry.UpdatedAt,
      entry.Notes
        .Select(note => Note(note))
        .ToList());

  /// <summary>
  ///   The author is id and user name only; <see cref="EntryNote.Author" /> may be loaded or not
  /// </summary>
  public static EntryNoteDto Note(EntryNote note, string? authorName = null)
    => new(note.Id, note.AuthorId, authorName ?? note.Author?.UserName ?? string.Empty, note.Text, note.CreatedAt, note.UpdatedAt);

  public static PrivateNoteDto PrivateNote(PrivateNote note) => new(note.Id, note.Text, note.CreatedAt, note.UpdatedAt);

  public static InviteDto Invite(InviteInfo info)
    => new(info.Invite.Id, info.Status, info.Invite.CreatedAt, info.Invite.ExpiresAt, info.Invite.Label);

  public static CreatedInviteDto Created(CreatedInvite created, DateTime now)
    => new(Invite(new InviteInfo(created.Invite, created.Invite.GetStatus(now))), $"/invite/{created.Token}");

  public static InvitePreviewDto Preview(InvitePreview preview) => new(preview.Status, preview.CampaignName, preview.DmName);

  public static CampaignMemberDto Member(CampaignMemberInfo member)
    => new(
      member.UserId,
      member.UserName,
      member.Role,
      member.JoinedAt,
      member.Characters
        .Select(Character)
        .ToList());

  public static MemberCharacterDto Character(MemberCharacter character)
    => new(
      character.Id,
      character.Name,
      character.Level,
      character.Classes
        .Select(entry => new MemberCharacterClassDto(entry.ClassName, entry.Level))
        .ToList());

  public static CharacterCampaignDto OfCharacter(Campaign campaign) => new(campaign.Id, campaign.Name, campaign.Status);

  #endregion
}
