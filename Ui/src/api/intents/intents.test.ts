import { describe, expect, it } from 'vitest'
import { HttpClient } from '../core/HttpClient'
import { RegisterIntent } from './auth'
import {
  AcceptHandoverIntent,
  AcceptInviteIntent,
  AddEntryNoteIntent,
  ArchiveCampaignIntent,
  AttachCharacterIntent,
  CreateInviteIntent,
  CreateStoryEntryIntent,
  DeleteCurrentUserIntent,
  DetachCharacterIntent,
  GetCampaignIntent,
  LeaveCampaignIntent,
  ListCampaignsIntent,
  ListCharacterCampaignsIntent,
  PreviewInviteIntent,
  ProposeHandoverIntent,
  RemoveCampaignMemberIntent,
  RevokeInviteIntent,
  UpdateStoryEntryIntent,
} from './campaigns'
import { CreateCardsPdfIntent } from './cards'
import { CreateCharacterIntent, GetCharacterPortraitIntent, ListCharactersIntent } from './characters'
import { GetChoiceOptionsIntent, RemoveSelectionIntent, SelectOptionsIntent } from './choices'
import {
  EquipItemIntent,
  GetStartingEquipmentIntent,
  TakeStartingEquipmentIntent,
  ToggleFeatureIntent,
} from './inventory'
import { LevelUpIntent, PreviewLevelUpIntent, UndoLevelIntent } from './levels'
import { GetClassIntent, GetSpellIntent } from './rules'
import { SetPreparedSpellsIntent } from './spells'

const http = new HttpClient()

describe('intents', () => {
  it.each([
    [new RegisterIntent({ userName: 'a', password: 'b' }), 'POST', '/api/auth/register', true],
    [
      new CreateCardsPdfIntent({ spells: ['fireball'], items: ['bag-of-holding'] }),
      'POST',
      '/api/cards.pdf',
      false,
    ],
    [new GetClassIntent('wizard'), 'GET', '/api/rules/classes/wizard', true],
    [new GetSpellIntent('fire-bolt'), 'GET', '/api/rules/spells/fire-bolt', true],
    [
      new ListCharactersIntent({ class: 'wizard', minLevel: 3 }),
      'GET',
      '/api/characters?class=wizard&minLevel=3',
      false,
    ],
    [new CreateCharacterIntent({
      name: 'E',
      speciesKey: 'elf',
      backgroundKey: 'sage',
      abilities: {
        str: 8,
        dex: 14,
        con: 13,
        int: 15,
        wis: 12,
        cha: 10,
      },
    }), 'POST', '/api/characters', false],
    [new GetCharacterPortraitIntent('c1'), 'GET', '/api/characters/c1/portrait', false],
    [new SelectOptionsIntent('c1', { selections: [] }), 'POST', '/api/characters/c1/choices', false],
    [new RemoveSelectionIntent('c1', 's1'), 'DELETE', '/api/characters/c1/selections/s1', false],
    [new PreviewLevelUpIntent('c1', 'wizard'), 'GET', '/api/characters/c1/level-up/preview?class=wizard', false],
    [
      new PreviewLevelUpIntent('c1', 'wizard', 'evoker'),
      'GET',
      '/api/characters/c1/level-up/preview?class=wizard&subclass=evoker',
      false,
    ],
    [new LevelUpIntent('c1', { classKey: 'wizard' }), 'POST', '/api/characters/c1/levels', false],
    [new UndoLevelIntent('c1'), 'DELETE', '/api/characters/c1/levels/last', false],
    [new GetStartingEquipmentIntent('c1'), 'GET', '/api/characters/c1/starting-equipment', false],
    [
      new TakeStartingEquipmentIntent('c1', 'Background', { optionKey: 'a' }),
      'POST',
      '/api/characters/c1/starting-equipment/Background',
      false,
    ],
    [new EquipItemIntent('c1', 'i1', { slot: 'Armor' }), 'PUT', '/api/characters/c1/items/i1/slot', false],
    [
      new ToggleFeatureIntent('c1', 'barbarian.rage', { active: true }),
      'PUT',
      '/api/characters/c1/toggles/barbarian.rage',
      false,
    ],
    [
      new SetPreparedSpellsIntent('c1', 'wizard', { spellKeys: [] }),
      'PUT',
      '/api/characters/c1/prepared-spells/wizard',
      false,
    ],
    [new ListCampaignsIntent(), 'GET', '/api/campaigns', false],
    [new GetCampaignIntent('c1'), 'GET', '/api/campaigns/c1', false],
    [new ArchiveCampaignIntent('c1'), 'POST', '/api/campaigns/c1/archive', false],
    [new CreateStoryEntryIntent('c1', { title: 'Day one' }), 'POST', '/api/campaigns/c1/entries', false],
    [new UpdateStoryEntryIntent('c1', 'e1', { dmOnly: true }), 'PATCH', '/api/campaigns/c1/entries/e1', false],
    [new AddEntryNoteIntent('c1', 'e1', { text: 'hi' }), 'POST', '/api/campaigns/c1/entries/e1/notes', false],
    [new CreateInviteIntent('c1', { days: 7 }), 'POST', '/api/campaigns/c1/invites', false],
    [new RevokeInviteIntent('c1', 'i1'), 'DELETE', '/api/campaigns/c1/invites/i1', false],
    [new PreviewInviteIntent('a/b+c'), 'GET', '/api/invites/a%2Fb%2Bc', false],
    [new AcceptInviteIntent('tok', { characterId: 'ch1' }), 'POST', '/api/invites/tok/accept', false],
    [new LeaveCampaignIntent('c1'), 'DELETE', '/api/campaigns/c1/members/me', false],
    [new RemoveCampaignMemberIntent('c1', 'u1'), 'DELETE', '/api/campaigns/c1/members/u1', false],
    [new AttachCharacterIntent('c1', 'ch1'), 'POST', '/api/campaigns/c1/characters/ch1', false],
    [new DetachCharacterIntent('c1', 'ch1'), 'DELETE', '/api/campaigns/c1/characters/ch1', false],
    [new ProposeHandoverIntent('c1', { toUserId: 'u1' }), 'POST', '/api/campaigns/c1/handover', false],
    [new AcceptHandoverIntent('c1'), 'POST', '/api/campaigns/c1/handover/accept', false],
    [new ListCharacterCampaignsIntent('ch1'), 'GET', '/api/characters/ch1/campaigns', false],
    [new DeleteCurrentUserIntent(), 'DELETE', '/api/users/me', false],
  ] as const)('%o', (intent, method, url, anonymous) => {
    expect(intent.method).toBe(method)
    expect(http.url(intent)).toBe(url)
    expect(intent.anonymous).toBe(anonymous)
  })

  it('parses the optionsUrl of a pending choice', () => {
    const intent = GetChoiceOptionsIntent.fromUrl(
      '/api/characters/0c1/choices/magic-initiate.wizard.spell/options?parentRef=p1&preview=wizard%3Aevoker',
      { level: 1, includeDisabled: true },
    )

    expect(intent.characterId).toBe('0c1')
    expect(intent.choiceKey).toBe('magic-initiate.wizard.spell')
    expect(intent.query).toEqual({
      parentRef: 'p1',
      preview: 'wizard:evoker',
      level: 1,
      includeDisabled: true,
    })
    expect(http.url(intent)).toBe(
      '/api/characters/0c1/choices/magic-initiate.wizard.spell/options?parentRef=p1&preview=wizard%3Aevoker&level=1&includeDisabled=true',
    )
  })

  it('reads the card PDF as blob and sends the keys as body', () => {
    const intent = new CreateCardsPdfIntent({ spells: ['fireball'], items: [] })

    expect(intent.responseKind).toBe('blob')
    expect(intent.body).toEqual({ spells: ['fireball'], items: [] })
  })

  it('rejects urls of other routes', () => {
    expect(() => GetChoiceOptionsIntent.fromUrl('/api/characters/c1/choices')).toThrow()
  })
})
