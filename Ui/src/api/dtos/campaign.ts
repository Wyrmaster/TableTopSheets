// Source: Api/Library/Contracts/Campaign*.cs, StoryEntryDto.cs, EntryNoteDto.cs, PrivateNoteDto.cs, Invite*.cs,
// Member*.cs, HandoverDto.cs; enums: Common/Enum/Campaign
import type { Guid, IsoDateTime } from './common'

export const CampaignStatuses = ['Draft', 'Active', 'Archived'] as const
export type CampaignStatusEnum = (typeof CampaignStatuses)[number]

export const CampaignRoles = ['Dm', 'Player'] as const
export type CampaignRoleEnum = (typeof CampaignRoles)[number]

export const InviteStatuses = ['Open', 'Used', 'Expired', 'Revoked'] as const
export type InviteStatusEnum = (typeof InviteStatuses)[number]

/** Days an invite can last */
export const InviteDays = [1, 7, 30] as const
export type InviteDaysValue = (typeof InviteDays)[number]

/** Offer of the DM role */
export interface HandoverDto {
  toUserId: Guid
  toUserName: string
  createdAt: IsoDateTime
}

/** Row of the campaign list; `handoverOffered` is true when the DM role is offered to the signed in user */
export interface CampaignSummaryDto {
  id: Guid
  name: string
  status: CampaignStatusEnum
  role: CampaignRoleEnum
  dmName: string
  playerCount: number
  handoverOffered: boolean
}

/** A campaign with the role of the signed in user; `handover` is only set for the DM and the proposed player */
export interface CampaignDto {
  id: Guid
  name: string
  description: string
  status: CampaignStatusEnum
  role: CampaignRoleEnum
  dmName: string
  playerCount: number
  createdAt: IsoDateTime
  handover: HandoverDto | null
}

/** New campaign; the creator is its DM */
export interface CreateCampaignDto {
  name: string
  description?: string | null
}

/** Changes of a campaign; missing values stay */
export interface UpdateCampaignDto {
  name?: string | null
  description?: string | null
}

/** Player the DM role is offered to */
export interface ProposeHandoverDto {
  toUserId: Guid
}

/** Note on a story entry */
export interface EntryNoteDto {
  id: Guid
  authorId: Guid
  authorName: string
  text: string
  createdAt: IsoDateTime
  updatedAt: IsoDateTime
}

/** Story entry with its notes; `date` is a calendar date (`2026-12-03`) */
export interface StoryEntryDto {
  id: Guid
  date: string
  title: string
  text: string
  dmOnly: boolean
  createdAt: IsoDateTime
  updatedAt: IsoDateTime
  notes: EntryNoteDto[]
}

/** New story entry; the date defaults to today */
export interface CreateStoryEntryDto {
  title: string
  text?: string | null
  date?: string | null
  dmOnly?: boolean
}

/** Changes of a story entry; missing values stay */
export interface UpdateStoryEntryDto {
  title?: string | null
  text?: string | null
  date?: string | null
  dmOnly?: boolean | null
}

/** Text of a new or edited note */
export interface NoteTextDto {
  text: string
}

/** Private note of the signed in user */
export interface PrivateNoteDto {
  id: Guid
  text: string
  createdAt: IsoDateTime
  updatedAt: IsoDateTime
}

/** Invite of the DM's list: status, dates and a short label, never the link */
export interface InviteDto {
  id: Guid
  status: InviteStatusEnum
  createdAt: IsoDateTime
  expiresAt: IsoDateTime
  label: string
}

/** New invite */
export interface CreateInviteDto {
  days: number
}

/** A new invite; `path` (`/invite/{token}`) exists only in this answer, the UI adds the origin */
export interface CreatedInviteDto {
  invite: InviteDto
  path: string
}

/** What an invite link shows; the names are only set while the invite is open */
export interface InvitePreviewDto {
  status: InviteStatusEnum
  campaignName: string | null
  dmName: string | null
}

/** Accept an invite, optionally with one of the user's characters */
export interface AcceptInviteDto {
  characterId?: Guid | null
}

/** Levels of a character in one class */
export interface MemberCharacterClassDto {
  className: string
  level: number
}

/** A character in a campaign as other members see it */
export interface MemberCharacterDto {
  id: Guid
  name: string
  level: number
  classes: MemberCharacterClassDto[]
}

/** The DM or a player with their characters; `joinedAt` is null for the DM */
export interface CampaignMemberDto {
  userId: Guid
  userName: string
  role: CampaignRoleEnum
  joinedAt: IsoDateTime | null
  characters: MemberCharacterDto[]
}

/** Campaign a character is part of */
export interface CharacterCampaignDto {
  id: Guid
  name: string
  status: CampaignStatusEnum
}
