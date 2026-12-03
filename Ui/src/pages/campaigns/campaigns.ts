import type { CampaignRoleEnum, CampaignStatusEnum, InviteStatusEnum } from '@/api'

/** Tabs of a campaign page in display order; `dmOnly` tabs are hidden from players */
export const CampaignTabs = [
  {
    key: 'story',
    label: 'Story',
    dmOnly: false,
  },
  {
    key: 'players',
    label: 'Players',
    dmOnly: false,
  },
  {
    key: 'notes',
    label: 'My notes',
    dmOnly: false,
  },
  {
    key: 'settings',
    label: 'Settings',
    dmOnly: true,
  },
] as const

export type CampaignTabKey = (typeof CampaignTabs)[number]['key']

/**
 * Tabs the role can open
 *
 * @param role role of the signed in user in the campaign
 */
export const tabsFor = (role: CampaignRoleEnum) => {
  return CampaignTabs.filter((tab) => !tab.dmOnly || role === 'Dm')
}

/**
 * Only characters with a class (level above 0) can take part in a campaign; drafts can't
 *
 * @param character any character summary
 */
export const isPlayable = (character: { level: number }): boolean => character.level > 0

/** Archived campaigns are read-only for everyone: no edit control is shown */
export const isReadOnly = (status: CampaignStatusEnum): boolean => {
  return status === 'Archived'
}

/**
 * Whether the signed in user can change the story, invites and settings now
 *
 * @param role role of the signed in user
 * @param status status of the campaign
 */
export const canManage = (role: CampaignRoleEnum, status: CampaignStatusEnum): boolean => {
  return role === 'Dm' && !isReadOnly(status)
}

const statusLabels: Record<CampaignStatusEnum, string> = {
  Draft: 'Draft',
  Active: 'Active',
  Archived: 'Archived',
}

/** Chakra color palette of a status badge */
const statusPalettes: Record<CampaignStatusEnum, string> = {
  Draft: 'gray',
  Active: 'green',
  Archived: 'orange',
}

export const statusLabel = (status: CampaignStatusEnum): string => statusLabels[status]

export const statusPalette = (status: CampaignStatusEnum): string => statusPalettes[status]

export const roleLabel = (role: CampaignRoleEnum): string => (role === 'Dm' ? 'DM' : 'Player')

const inviteLabels: Record<InviteStatusEnum, string> = {
  Open: 'Open',
  Used: 'Used',
  Expired: 'Expired',
  Revoked: 'Revoked',
}

const invitePalettes: Record<InviteStatusEnum, string> = {
  Open: 'green',
  Used: 'blue',
  Expired: 'gray',
  Revoked: 'red',
}

export const inviteStatusLabel = (status: InviteStatusEnum): string => inviteLabels[status]

export const inviteStatusPalette = (status: InviteStatusEnum): string => invitePalettes[status]

/**
 * Full link of an invite: the origin plus the path of the creation answer
 *
 * @param origin origin of the app, e.g. `https://example.org`
 * @param path path from the API (`/invite/{token}`)
 */
export const inviteUrl = (origin: string, path: string): string => {
  return `${origin.replace(/\/+$/, '')}${path.startsWith('/') ? '' : '/'}${path}`
}

/**
 * Route of a campaign page
 *
 * @param campaignId id of the campaign
 * @param tab tab to open
 */
export const campaignRoute = (campaignId: string, tab: CampaignTabKey = 'story'): string => {
  return `/campaigns/${encodeURIComponent(campaignId)}/${tab}`
}

/**
 * Date of an entry (`2026-12-03`) for display, without a time zone shift
 *
 * @param date calendar date as the API sends it
 */
export const formatEntryDate = (date: string): string => {
  const [year, month, day] = date.split('-').map(Number)
  if (!year || !month || !day) {
    return date
  }

  return new Date(year, month - 1, day).toLocaleDateString(undefined, {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
  })
}

/** Today as a calendar date (`2026-12-03`) in local time, the default of the entry editor */
export const today = (): string => {
  const now = new Date()
  const month = String(now.getMonth() + 1).padStart(2, '0')
  const day = String(now.getDate()).padStart(2, '0')
  return `${now.getFullYear()}-${month}-${day}`
}
