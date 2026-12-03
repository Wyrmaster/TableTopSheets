# Campaigns, stories and invites: what changes

Status: Done

Detailed: [Spec](spec.md) · [Plan](plan.md) · [Tasks](tasks.md) — Readable: [Spec](spec-humanreadable.md) · [Plan](plan-humanreadable.md) · [Tasks](tasks-humanreadable.md)

## Why

Right now every character stands alone. A Dungeon Master has no place in the app to gather the group, keep a log of the
sessions, or let players join without passing characters around. This is the first of three DM-mode features: the
campaign itself. Level-up control and DM-given features (003) and campaign items, spells and shop prices (004) come
later.

## What you'll get

### Campaigns → [FR-1](spec.md#fr-1-campaigns)

A "Campaigns" page lists the campaigns you run and the ones you play in. You create one with a name; you become its DM
and can rename it. Works on phone and desktop.

- [x] You can create a campaign and are its DM → [AC-1.1](spec.md#ac-1-1)
- [x] The list shows all your campaigns with status and role → [AC-1.2](spec.md#ac-1-2)
- [x] Only the DM can change name and description → [AC-1.3](spec.md#ac-1-3)
- [x] A name is required; no limits on lengths or on how many campaigns → [AC-1.4](spec.md#ac-1-4)
- [x] Usable on phone and desktop → [AC-1.5](spec.md#ac-1-5)

### Draft, Active, Archived → [FR-2](spec.md#fr-2-lifecycle)

A new campaign is a Draft (set up, no invites). The DM starts it (Active), can archive it when it is over (read-only
for everyone) and bring it back later.

- [x] DM can start, archive and reactivate → [AC-2.1](spec.md#ac-2-1)
- [x] Invites only work while Active → [AC-2.2](spec.md#ac-2-2)
- [x] Archived means nothing can be changed → [AC-2.3](spec.md#ac-2-3)
- [x] Archiving cancels open invites → [AC-2.4](spec.md#ac-2-4)
- [x] Status is visible, buttons only for the DM → [AC-2.5](spec.md#ac-2-5)
- [x] Everyone in an archived campaign can still open it and read back → [AC-2.6](spec.md#ac-2-6)

### The story → [FR-3](spec.md#fr-3-story-entries)

The DM writes session entries (date, title, text). Players read them, newest first. The DM can mark an entry DM-only
so players never see it.

- [x] DM creates entries with a real date → [AC-3.1](spec.md#ac-3-1)
- [x] DM edits and deletes entries → [AC-3.2](spec.md#ac-3-2)
- [x] Newest first, line breaks kept → [AC-3.3](spec.md#ac-3-3)
- [x] DM-only entries are really hidden from players → [AC-3.4](spec.md#ac-3-4)
- [x] Plain text only, title required, no length limit → [AC-3.5](spec.md#ac-3-5)
- [x] Comfortable on a phone → [AC-3.6](spec.md#ac-3-6)

### Notes → [FR-4](spec.md#fr-4-notes)

Everyone in the campaign can leave notes on an entry, and everyone sees them. You edit and delete only your own; the
DM can delete any.

- [x] Add a note → [AC-4.1](spec.md#ac-4-1)
- [x] Everyone sees all notes with author and time → [AC-4.2](spec.md#ac-4-2)
- [x] Players change only their own notes → [AC-4.3](spec.md#ac-4-3)
- [x] DM can delete any note, edit only his own → [AC-4.4](spec.md#ac-4-4)
- [x] Notes on a DM-only entry are hidden with it → [AC-4.5](spec.md#ac-4-5)
- [x] Plain text, no length limit → [AC-4.6](spec.md#ac-4-6)

### Invites → [FR-5](spec.md#fr-5-invites)

When the campaign is Active the DM creates an invite link and sends it to a player. The link works once, the DM picks how long
it stays valid (1, 7 or 30 days, 7 is preselected) and can cancel it. The player has to sign in, then joins. At most 8 players.

- [x] DM creates and copies an invite link → [AC-5.1](spec.md#ac-5-1)
- [x] One use only → [AC-5.2](spec.md#ac-5-2)
- [x] DM picks 1, 7 or 30 days (7 default), then it expires → [AC-5.3](spec.md#ac-5-3)
- [x] DM can revoke → [AC-5.4](spec.md#ac-5-4)
- [x] Not signed in: sign in first, then back to the invite → [AC-5.5](spec.md#ac-5-5)
- [x] Joining makes you a player; members get a message instead → [AC-5.6](spec.md#ac-5-6)
- [x] Full campaign (8 players) refuses joiners → [AC-5.7](spec.md#ac-5-7)
- [x] Links can't be guessed and reveal almost nothing → [AC-5.8](spec.md#ac-5-8)
- [x] Works on phone and desktop → [AC-5.9](spec.md#ac-5-9)

### Players and their characters → [FR-6](spec.md#fr-6-members-and-characters)

The DM can also play in their own campaign with a character. When joining you can bring an existing character, make a new one, or skip it. A character can be in several
campaigns. Characters always stay yours. If you leave, or the DM removes you, your characters stay with you and keep
working, only the link to the campaign is gone.

- [x] Choose a character when joining → [AC-6.1](spec.md#ac-6-1)
- [x] Attach or detach characters later → [AC-6.2](spec.md#ac-6-2)
- [x] One character in many campaigns, never someone else's → [AC-6.3](spec.md#ac-6-3)
- [x] The DM can bring or create their own character too → [AC-6.4](spec.md#ac-6-4)
- [x] Someone who left or was removed loses access → [AC-6.10](spec.md#ac-6-10)
- [x] Member list shows name, class and level only → [AC-6.11](spec.md#ac-6-11)
- [x] Leaving keeps your characters fully usable → [AC-6.5](spec.md#ac-6-5)
- [x] Same when the DM removes you → [AC-6.6](spec.md#ac-6-6)
- [x] You can be invited again → [AC-6.7](spec.md#ac-6-7)
- [x] A character page shows its campaigns → [AC-6.8](spec.md#ac-6-8)
- [x] Leave/remove asks to confirm, not while Archived → [AC-6.9](spec.md#ac-6-9)

### Handing over the DM role → [FR-7](spec.md#fr-7-dm-handover)

The DM offers the role to one player. That player accepts or declines. On accept, the old DM becomes a player.

- [x] Offer to a player of the campaign only → [AC-7.1](spec.md#ac-7-1)
- [x] One offer at a time → [AC-7.2](spec.md#ac-7-2)
- [x] Only the offered player can answer → [AC-7.3](spec.md#ac-7-3)
- [x] DM can withdraw the offer → [AC-7.4](spec.md#ac-7-4)
- [x] After accepting there is exactly one DM; the old DM keeps their character as a player → [AC-7.5](spec.md#ac-7-5)
- [x] The old DM loses DM powers and DM-only entries → [AC-7.6](spec.md#ac-7-6)
- [x] Old invites are void → [AC-7.7](spec.md#ac-7-7)
- [x] Offer cancels itself if the campaign is archived or the player leaves → [AC-7.8](spec.md#ac-7-8)

### Deleting a campaign → [FR-8](spec.md#fr-8-deleting-a-campaign)

The DM can delete a campaign once it is archived, after confirming. Deleting is permanent and the campaign is gone for
everyone. Characters are never deleted. To keep a finished campaign readable, archive it instead.

- [x] Only the DM, only when archived, with confirmation → [AC-8.1](spec.md#ac-8-1)
- [x] Characters are untouched → [AC-8.2](spec.md#ac-8-2)
- [x] Invites and offers stop working → [AC-8.3](spec.md#ac-8-3)
- [x] After a delete it is gone for everyone → [AC-8.4](spec.md#ac-8-4)

### Who may do what → [FR-9](spec.md#fr-9-access)

All of this is enforced on the server.

- [x] Sign-in required → [AC-9.1](spec.md#ac-9-1)
- [x] Only the DM manages → [AC-9.2](spec.md#ac-9-2)
- [x] Only members can read; outsiders learn nothing → [AC-9.3](spec.md#ac-9-3)
- [x] Access follows current membership → [AC-9.4](spec.md#ac-9-4)
- [x] No reaching other users' characters or campaigns → [AC-9.5](spec.md#ac-9-5)
- [x] The DM gets no extra access to player characters yet → [AC-9.6](spec.md#ac-9-6)

### Private notes → [FR-10](spec.md#fr-10-private-notes)

Everyone, the DM too, gets a private notes section in the campaign that only they can see, not even the DM.

- [x] Create, edit and delete your private notes → [AC-10.1](spec.md#ac-10-1)
- [x] Nobody else ever receives them → [AC-10.2](spec.md#ac-10-2)
- [x] They stay with you after a handover, are gone when you leave or the campaign is deleted → [AC-10.3](spec.md#ac-10-3)
- [x] Read-only while archived → [AC-10.4](spec.md#ac-10-4)
- [x] Easy to reach on phone and desktop → [AC-10.5](spec.md#ac-10-5)

### Deleting your account → [FR-11](spec.md#fr-11-account-deletion)

You can't delete your account while you are DM of a campaign. The app shows which ones; hand each over (the other
player has to accept) or delete it first.

- [x] Refused while DM, with the campaign list → [AC-11.1](spec.md#ac-11-1)
- [x] Possible once you are DM of nothing → [AC-11.2](spec.md#ac-11-2)
- [x] A handover not yet accepted still blocks it → [AC-11.3](spec.md#ac-11-3)

## Not part of it

- DM level-up control, DM-given feats and slots (003); campaign items, spells, shop prices (004)
- DM access to players' sheets, dice, maps, combat, chat
- Live updates, notifications, e-mail invites, images, co-DMs, public campaigns, in-world dates
- Length limits and a limit on the number of campaigns (only the 8 players stay)

## Decided

Open questions: none. Accepted assumptions: someone who left or was removed loses access to the campaign (characters
stay usable); deleting a campaign is permanent, removes it for everyone and is only offered once archived; private
notes are visible only to their author, one section per person and campaign. See [Decided](spec.md#decided).
