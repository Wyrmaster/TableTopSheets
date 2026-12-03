// Routes: Api/Library/Endpoints/CampaignEndpoints.cs, StoryEndpoints.cs, InviteEndpoints.cs, MemberEndpoints.cs,
// HandoverEndpoints.cs, AccountEndpoints.cs
import { BodyIntent, Intent, segment } from '../core/Intent'
import type {
  AcceptInviteDto,
  CampaignDto,
  CampaignMemberDto,
  CampaignSummaryDto,
  CharacterCampaignDto,
  CreateCampaignDto,
  CreateInviteDto,
  CreateStoryEntryDto,
  CreatedInviteDto,
  EntryNoteDto,
  InviteDto,
  InvitePreviewDto,
  NoteTextDto,
  PrivateNoteDto,
  ProposeHandoverDto,
  StoryEntryDto,
  UpdateCampaignDto,
  UpdateStoryEntryDto,
} from '../dtos/campaign'
import type { Guid } from '../dtos/common'

/**
 * Path of a campaign route
 *
 * @param campaignId id of the campaign
 * @param suffix rest of the route, e.g. `/entries`
 */
export const campaignPath = (campaignId: Guid, suffix = ''): string => {
  return `/api/campaigns/${segment(campaignId)}${suffix}`
}

/** list the campaigns the signed in user runs or plays in */
export class ListCampaignsIntent extends Intent<CampaignSummaryDto[]> {
  readonly method = 'GET'

  /** Route of the intent */
  get path() {
    return '/api/campaigns'
  }
}

/** create a Draft campaign; the creator is its DM (201) */
export class CreateCampaignIntent extends BodyIntent<CreateCampaignDto, CampaignDto> {
  readonly method = 'POST'

  /**
   * @param body request body
   */
  constructor(body: CreateCampaignDto) {
    super(body)
  }

  /** Route of the intent */
  get path() {
    return '/api/campaigns'
  }
}

/** a campaign (404 for non-members) */
export class GetCampaignIntent extends Intent<CampaignDto> {
  readonly method = 'GET'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId)
  }
}

/** change name and description (DM only, not while archived) */
export class UpdateCampaignIntent extends BodyIntent<UpdateCampaignDto, CampaignDto> {
  readonly method = 'PATCH'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   * @param body request body
   */
  constructor(campaignId: Guid, body: UpdateCampaignDto) {
    super(body)
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId)
  }
}

/** delete an archived campaign with everything in it (DM only; 204) */
export class DeleteCampaignIntent extends Intent<void> {
  readonly method = 'DELETE'
  override readonly responseKind = 'none'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId)
  }
}

/** Draft to Active (DM only) */
export class StartCampaignIntent extends Intent<CampaignDto> {
  readonly method = 'POST'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/start')
  }
}

/** Active to Archived (DM only); revokes open invites */
export class ArchiveCampaignIntent extends Intent<CampaignDto> {
  readonly method = 'POST'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/archive')
  }
}

/** Archived to Active (DM only) */
export class ReactivateCampaignIntent extends Intent<CampaignDto> {
  readonly method = 'POST'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/reactivate')
  }
}

/** story entries newest first with their notes (no DM-only entries for players) */
export class ListStoryEntriesIntent extends Intent<StoryEntryDto[]> {
  readonly method = 'GET'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/entries')
  }
}

/** add a story entry (DM only; 201, the body is the new entry) */
export class CreateStoryEntryIntent extends BodyIntent<CreateStoryEntryDto, StoryEntryDto> {
  readonly method = 'POST'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   * @param body request body
   */
  constructor(campaignId: Guid, body: CreateStoryEntryDto) {
    super(body)
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/entries')
  }
}

/** change a story entry, also its DM-only mark (DM only) */
export class UpdateStoryEntryIntent extends BodyIntent<UpdateStoryEntryDto, StoryEntryDto> {
  readonly method = 'PATCH'

  readonly campaignId: Guid
  readonly entryId: Guid

  /**
   * @param campaignId id of the campaign
   * @param entryId id of the entry
   * @param body request body
   */
  constructor(campaignId: Guid, entryId: Guid, body: UpdateStoryEntryDto) {
    super(body)
    this.campaignId = campaignId
    this.entryId = entryId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, `/entries/${segment(this.entryId)}`)
  }
}

/** delete a story entry with its notes (DM only; 204) */
export class DeleteStoryEntryIntent extends Intent<void> {
  readonly method = 'DELETE'
  override readonly responseKind = 'none'

  readonly campaignId: Guid
  readonly entryId: Guid

  /**
   * @param campaignId id of the campaign
   * @param entryId id of the entry
   */
  constructor(campaignId: Guid, entryId: Guid) {
    super()
    this.campaignId = campaignId
    this.entryId = entryId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, `/entries/${segment(this.entryId)}`)
  }
}

/** add a note to an entry the user can see (201) */
export class AddEntryNoteIntent extends BodyIntent<NoteTextDto, EntryNoteDto> {
  readonly method = 'POST'

  readonly campaignId: Guid
  readonly entryId: Guid

  /**
   * @param campaignId id of the campaign
   * @param entryId id of the entry
   * @param body request body
   */
  constructor(campaignId: Guid, entryId: Guid, body: NoteTextDto) {
    super(body)
    this.campaignId = campaignId
    this.entryId = entryId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, `/entries/${segment(this.entryId)}/notes`)
  }
}

/** edit an own note */
export class EditEntryNoteIntent extends BodyIntent<NoteTextDto, EntryNoteDto> {
  readonly method = 'PATCH'

  readonly campaignId: Guid
  readonly noteId: Guid

  /**
   * @param campaignId id of the campaign
   * @param noteId id of the note
   * @param body request body
   */
  constructor(campaignId: Guid, noteId: Guid, body: NoteTextDto) {
    super(body)
    this.campaignId = campaignId
    this.noteId = noteId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, `/notes/${segment(this.noteId)}`)
  }
}

/** delete an own note; the DM can delete any (204) */
export class DeleteEntryNoteIntent extends Intent<void> {
  readonly method = 'DELETE'
  override readonly responseKind = 'none'

  readonly campaignId: Guid
  readonly noteId: Guid

  /**
   * @param campaignId id of the campaign
   * @param noteId id of the note
   */
  constructor(campaignId: Guid, noteId: Guid) {
    super()
    this.campaignId = campaignId
    this.noteId = noteId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, `/notes/${segment(this.noteId)}`)
  }
}

/** the private notes of the signed in user */
export class ListPrivateNotesIntent extends Intent<PrivateNoteDto[]> {
  readonly method = 'GET'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/private-notes')
  }
}

/** add a private note (201) */
export class AddPrivateNoteIntent extends BodyIntent<NoteTextDto, PrivateNoteDto> {
  readonly method = 'POST'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   * @param body request body
   */
  constructor(campaignId: Guid, body: NoteTextDto) {
    super(body)
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/private-notes')
  }
}

/** edit an own private note */
export class EditPrivateNoteIntent extends BodyIntent<NoteTextDto, PrivateNoteDto> {
  readonly method = 'PATCH'

  readonly campaignId: Guid
  readonly noteId: Guid

  /**
   * @param campaignId id of the campaign
   * @param noteId id of the note
   * @param body request body
   */
  constructor(campaignId: Guid, noteId: Guid, body: NoteTextDto) {
    super(body)
    this.campaignId = campaignId
    this.noteId = noteId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, `/private-notes/${segment(this.noteId)}`)
  }
}

/** delete an own private note (204) */
export class DeletePrivateNoteIntent extends Intent<void> {
  readonly method = 'DELETE'
  override readonly responseKind = 'none'

  readonly campaignId: Guid
  readonly noteId: Guid

  /**
   * @param campaignId id of the campaign
   * @param noteId id of the note
   */
  constructor(campaignId: Guid, noteId: Guid) {
    super()
    this.campaignId = campaignId
    this.noteId = noteId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, `/private-notes/${segment(this.noteId)}`)
  }
}

/** invites of the campaign with status and dates (DM only) */
export class ListInvitesIntent extends Intent<InviteDto[]> {
  readonly method = 'GET'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/invites')
  }
}

/** create an invite for 1, 7 or 30 days (DM only, Active only; 201); the answer carries the link path once */
export class CreateInviteIntent extends BodyIntent<CreateInviteDto, CreatedInviteDto> {
  readonly method = 'POST'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   * @param body request body
   */
  constructor(campaignId: Guid, body: CreateInviteDto) {
    super(body)
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/invites')
  }
}

/** revoke an open invite (DM only; 204) */
export class RevokeInviteIntent extends Intent<void> {
  readonly method = 'DELETE'
  override readonly responseKind = 'none'

  readonly campaignId: Guid
  readonly inviteId: Guid

  /**
   * @param campaignId id of the campaign
   * @param inviteId id of the invite
   */
  constructor(campaignId: Guid, inviteId: Guid) {
    super()
    this.campaignId = campaignId
    this.inviteId = inviteId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, `/invites/${segment(this.inviteId)}`)
  }
}

/** what an invite link leads to (names only while it is open; 404 for an unknown token) */
export class PreviewInviteIntent extends Intent<InvitePreviewDto> {
  readonly method = 'GET'

  readonly token: string

  /**
   * @param token token of the invite link
   */
  constructor(token: string) {
    super()
    this.token = token
  }

  /** Route of the intent */
  get path() {
    return `/api/invites/${segment(this.token)}`
  }
}

/** join the campaign as a player, optionally with an own character */
export class AcceptInviteIntent extends BodyIntent<AcceptInviteDto, CampaignDto> {
  readonly method = 'POST'

  readonly token: string

  /**
   * @param token token of the invite link
   * @param body request body
   */
  constructor(token: string, body: AcceptInviteDto) {
    super(body)
    this.token = token
  }

  /** Route of the intent */
  get path() {
    return `/api/invites/${segment(this.token)}/accept`
  }
}

/** the DM and the players with their characters */
export class ListCampaignMembersIntent extends Intent<CampaignMemberDto[]> {
  readonly method = 'GET'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/members')
  }
}

/** leave the campaign (204) */
export class LeaveCampaignIntent extends Intent<void> {
  readonly method = 'DELETE'
  override readonly responseKind = 'none'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/members/me')
  }
}

/** remove a player (DM only; 204) */
export class RemoveCampaignMemberIntent extends Intent<void> {
  readonly method = 'DELETE'
  override readonly responseKind = 'none'

  readonly campaignId: Guid
  readonly userId: Guid

  /**
   * @param campaignId id of the campaign
   * @param userId id of the user
   */
  constructor(campaignId: Guid, userId: Guid) {
    super()
    this.campaignId = campaignId
    this.userId = userId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, `/members/${segment(this.userId)}`)
  }
}

/** bring an own character into the campaign (204) */
export class AttachCharacterIntent extends Intent<void> {
  readonly method = 'POST'
  override readonly responseKind = 'none'

  readonly campaignId: Guid
  readonly characterId: Guid

  /**
   * @param campaignId id of the campaign
   * @param characterId id of the character
   */
  constructor(campaignId: Guid, characterId: Guid) {
    super()
    this.campaignId = campaignId
    this.characterId = characterId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, `/characters/${segment(this.characterId)}`)
  }
}

/** take an own character out of the campaign (204) */
export class DetachCharacterIntent extends Intent<void> {
  readonly method = 'DELETE'
  override readonly responseKind = 'none'

  readonly campaignId: Guid
  readonly characterId: Guid

  /**
   * @param campaignId id of the campaign
   * @param characterId id of the character
   */
  constructor(campaignId: Guid, characterId: Guid) {
    super()
    this.campaignId = campaignId
    this.characterId = characterId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, `/characters/${segment(this.characterId)}`)
  }
}

/** campaigns an own character is part of */
export class ListCharacterCampaignsIntent extends Intent<CharacterCampaignDto[]> {
  readonly method = 'GET'

  readonly characterId: Guid

  /**
   * @param characterId id of the character
   */
  constructor(characterId: Guid) {
    super()
    this.characterId = characterId
  }

  /** Route of the intent */
  get path() {
    return `/api/characters/${segment(this.characterId)}/campaigns`
  }
}

/** offer the DM role to a player (DM only; 204) */
export class ProposeHandoverIntent extends BodyIntent<ProposeHandoverDto, void> {
  readonly method = 'POST'
  override readonly responseKind = 'none'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   * @param body request body
   */
  constructor(campaignId: Guid, body: ProposeHandoverDto) {
    super(body)
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/handover')
  }
}

/** withdraw the pending offer (DM only; 204) */
export class WithdrawHandoverIntent extends Intent<void> {
  readonly method = 'DELETE'
  override readonly responseKind = 'none'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/handover')
  }
}

/** the offered player becomes DM (204) */
export class AcceptHandoverIntent extends Intent<void> {
  readonly method = 'POST'
  override readonly responseKind = 'none'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/handover/accept')
  }
}

/** the offered player declines (204) */
export class DeclineHandoverIntent extends Intent<void> {
  readonly method = 'POST'
  override readonly responseKind = 'none'

  readonly campaignId: Guid

  /**
   * @param campaignId id of the campaign
   */
  constructor(campaignId: Guid) {
    super()
    this.campaignId = campaignId
  }

  /** Route of the intent */
  get path() {
    return campaignPath(this.campaignId, '/handover/decline')
  }
}

/** delete the account with its characters and memberships (204; 422 while DM of a campaign) */
export class DeleteCurrentUserIntent extends Intent<void> {
  readonly method = 'DELETE'
  override readonly responseKind = 'none'

  /** Route of the intent */
  get path() {
    return '/api/users/me'
  }
}
