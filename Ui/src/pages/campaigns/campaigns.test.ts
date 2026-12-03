import { describe, expect, it } from 'vitest'
import {
  campaignRoute,
  canManage,
  formatEntryDate,
  inviteStatusLabel,
  inviteUrl,
  isReadOnly,
  roleLabel,
  statusLabel,
  statusPalette,
  tabsFor,
  today,
} from './campaigns'

describe('campaign helpers', () => {
  it('shows the settings tab to the DM only', () => {
    expect(tabsFor('Dm').map((tab) => tab.key)).toEqual(['story', 'players', 'notes', 'settings'])
    expect(tabsFor('Player').map((tab) => tab.key)).toEqual(['story', 'players', 'notes'])
  })

  it.each([
    ['Draft', false],
    ['Active', false],
    ['Archived', true],
  ] as const)('%s is read-only: %s', (status, readOnly) => {
    expect(isReadOnly(status)).toBe(readOnly)
  })

  it('lets only the DM manage a campaign that is not archived', () => {
    expect(canManage('Dm', 'Draft')).toBe(true)
    expect(canManage('Dm', 'Active')).toBe(true)
    expect(canManage('Dm', 'Archived')).toBe(false)
    expect(canManage('Player', 'Active')).toBe(false)
  })

  it('names roles, statuses and invite statuses', () => {
    expect(roleLabel('Dm')).toBe('DM')
    expect(roleLabel('Player')).toBe('Player')
    expect(statusLabel('Archived')).toBe('Archived')
    expect(statusPalette('Active')).toBe('green')
    expect(inviteStatusLabel('Revoked')).toBe('Revoked')
  })

  it('builds the invite link from the origin and the path', () => {
    expect(inviteUrl('https://x.org', '/invite/abc')).toBe('https://x.org/invite/abc')
    expect(inviteUrl('https://x.org/', '/invite/abc')).toBe('https://x.org/invite/abc')
    expect(inviteUrl('https://x.org', 'invite/abc')).toBe('https://x.org/invite/abc')
  })

  it('builds campaign routes with escaped ids', () => {
    expect(campaignRoute('c1')).toBe('/campaigns/c1/story')
    expect(campaignRoute('a b', 'players')).toBe('/campaigns/a%20b/players')
  })

  it('formats entry dates without a time zone shift and keeps unreadable ones', () => {
    expect(formatEntryDate('2026-12-03')).toContain('3')
    expect(formatEntryDate('nonsense')).toBe('nonsense')
  })

  it('gives today as a calendar date', () => {
    expect(today()).toMatch(/^\d{4}-\d{2}-\d{2}$/)
  })
})
