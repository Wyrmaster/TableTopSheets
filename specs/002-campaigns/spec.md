# Campaigns, stories and invites

Status: Done

Detailed: [Spec](spec.md) · [Plan](plan.md) · [Tasks](tasks.md) — Readable: [Spec](spec-humanreadable.md) · [Plan](plan-humanreadable.md) · [Tasks](tasks-humanreadable.md)

Source brief: [specs/DMMode.md](../DMMode.md). The brief is split into three specs; this is the first (002).

## Problem

Today every character stands alone. A Dungeon Master (DM) has no place in the app to bring a group together, keep a
log of what happened in each session, or let players join without sharing characters by hand. 002 adds the base of a
DM mode: campaigns that a user runs as DM, a session log (the story), invite links for players, and handing the DM role
to another player. Later specs build on it (003 level-up gating and DM-granted features, 004 campaign-only items and
spells and shop prices).

## Feature requests

| FR                                                   | Where                      |
|------------------------------------------------------|----------------------------|
| [FR-1 Campaigns](#fr-1-campaigns)                    | Web app, API               |
| [FR-2 Lifecycle](#fr-2-lifecycle)                    | Web app, API               |
| [FR-3 Story entries](#fr-3-story-entries)            | Web app, API               |
| [FR-4 Notes](#fr-4-notes)                            | Web app, API               |
| [FR-5 Invites](#fr-5-invites)                        | Web app, API               |
| [FR-6 Members and characters](#fr-6-members-and-characters) | Web app, API        |
| [FR-7 DM handover](#fr-7-dm-handover)                | Web app, API               |
| [FR-8 Deleting a campaign](#fr-8-deleting-a-campaign) | Web app, API              |
| [FR-9 Access](#fr-9-access)                          | API (all of the above)     |
| [FR-10 Private notes](#fr-10-private-notes)          | Web app, API               |
| [FR-11 Account deletion](#fr-11-account-deletion)    | Web app, API               |

### FR-1 Campaigns

A signed-in user opens "Campaigns" from the main navigation. It lists the campaigns they run as DM and the ones they
play in, each with name, status and their role. They can create a campaign (name, optional description); the creator
is its DM; any user can do this. The DM can edit name and description. A campaign page shows its details, members and story. A user may run
several campaigns and play in several at once.

On the phone the list is one card per campaign and the campaign page uses tabs (Story, Players, Settings for the DM);
on desktop the list is a table or grid and the campaign page shows the same sections side by side or as tabs.

- [x] <a id="ac-1-1"></a>**AC-1.1** A signed-in user can create a campaign with a name; the new campaign starts as
      Draft and its creator is the DM
- [x] <a id="ac-1-2"></a>**AC-1.2** The list shows every campaign the user is DM or player of, with status and role
- [x] <a id="ac-1-3"></a>**AC-1.3** The DM can change name and description; players cannot
- [x] <a id="ac-1-4"></a>**AC-1.4** Name is required and must not be blank; there is no limit on the number of
      campaigns a user runs or plays in
- [x] <a id="ac-1-5"></a>**AC-1.5** The campaign list and campaign page are usable on a phone (no horizontal scrolling,
      tap targets as elsewhere in the app) and on desktop

### FR-2 Lifecycle

A campaign is Draft, Active or Archived. The DM moves it Draft to Active ("Start campaign"), Active to Archived
("Archive") and Archived back to Active ("Reactivate"). Draft is for setup: the DM can prepare story entries but
cannot invite yet. Archived is read-only for everyone: nothing is added, edited or removed (story, notes, members,
invites) until it is reactivated. Members can still open an archived campaign and look back at what happened.

- [x] <a id="ac-2-1"></a>**AC-2.1** The DM can start a Draft campaign, archive an Active one and reactivate an
      Archived one; no other transitions exist
- [x] <a id="ac-2-2"></a>**AC-2.2** Invites can be created and accepted only while the campaign is Active
- [x] <a id="ac-2-3"></a>**AC-2.3** While Archived, every write to the campaign (except reactivating and deleting it)
      is refused by the API and the UI shows the campaign as read-only
- [x] <a id="ac-2-4"></a>**AC-2.4** Archiving a campaign revokes its open invites; reactivating does not bring them back
- [x] <a id="ac-2-5"></a>**AC-2.5** The status is shown on the list and on the campaign page; only the DM sees the
      transition buttons
- [x] <a id="ac-2-6"></a>**AC-2.6** Members (DM and players) can open an Archived campaign read-only and read the story
      entries and notes they could see while it was Active (not DM-only entries for players); the list keeps showing
      it, marked Archived

### FR-3 Story entries

The DM writes the session log: entries with a date, a title and text. Entries are listed newest first by date. The DM
can edit and delete entries. Each entry can be marked DM-only; DM-only entries are hidden from players (for secrets and
prep). Players read the entries that are not DM-only.

- [x] <a id="ac-3-1"></a>**AC-3.1** The DM can create an entry with a real calendar date, title and text; the date
      defaults to today (no in-world dates)
- [x] <a id="ac-3-2"></a>**AC-3.2** The DM can edit and delete any entry (also in Draft; not while Archived)
- [x] <a id="ac-3-3"></a>**AC-3.3** Members see the story newest first by date, and the entry's text keeps its line
      breaks
- [x] <a id="ac-3-4"></a>**AC-3.4** The DM can mark an entry DM-only and un-mark it; players never receive DM-only
      entries (or their notes) from the API, not only hidden in the UI
- [x] <a id="ac-3-5"></a>**AC-3.5** Entry text is shown as plain text (no HTML is executed); title is required; there
      is no length limit
- [x] <a id="ac-3-6"></a>**AC-3.6** Entries are readable and editable on a phone (full-width editor, no side panel)

### FR-4 Notes

Any member can leave notes on a story entry they can see (players on visible entries, the DM on all). A note shows
its author and time. Notes are visible to the DM and all players of the campaign. A player edits and deletes only
their own notes; the DM can delete any note but does not edit other people's notes.

- [x] <a id="ac-4-1"></a>**AC-4.1** A member can add a note to an entry they can see
- [x] <a id="ac-4-2"></a>**AC-4.2** All members see all notes on entries they can see, with author and time
- [x] <a id="ac-4-3"></a>**AC-4.3** A player can edit and delete their own notes and no one else's
- [x] <a id="ac-4-4"></a>**AC-4.4** The DM can delete any note and edit only their own
- [x] <a id="ac-4-5"></a>**AC-4.5** A note on an entry that later becomes DM-only is hidden from players together with
      the entry and shows again if the entry is un-marked
- [x] <a id="ac-4-6"></a>**AC-4.6** Note text is plain text and not length-limited

### FR-5 Invites

While a campaign is Active, the DM creates an invite and gets a link (URL) to share outside the app. A link is
single-use, expires after a period the DM picks when creating it (1, 7 or 30 days, 7 preselected) and can be revoked
by the DM. The DM sees open invites (created, expires, status:
open, used, expired, revoked) and can create several at once. Opening the link requires being signed in (anonymous
visitors are sent to sign-in and return to the invite afterwards), shows the campaign name and DM name, and lets the
user accept. A campaign holds at most 8 players besides the DM (the DM's own character does not count against it).

- [x] <a id="ac-5-1"></a>**AC-5.1** The DM can create an invite while the campaign is Active and gets a copyable URL
      (copy button; on phones the share sheet where available)
- [x] <a id="ac-5-2"></a>**AC-5.2** An invite can be used once; a second attempt shows "invite already used"
- [x] <a id="ac-5-3"></a>**AC-5.3** When creating an invite the DM chooses 1, 7 or 30 days (7 by default); the invite
      expires that long after creation and an expired invite cannot be accepted
- [x] <a id="ac-5-4"></a>**AC-5.4** The DM can revoke an open invite; a revoked invite cannot be accepted
- [x] <a id="ac-5-5"></a>**AC-5.5** An anonymous visitor opening an invite URL is sent to sign-in and returns to the
      invite afterwards
- [x] <a id="ac-5-6"></a>**AC-5.6** Accepting makes the user a player of the campaign; a user who is already a member
      (also the DM) gets a clear message and the invite is not consumed
- [x] <a id="ac-5-7"></a>**AC-5.7** With 8 players the campaign refuses new joiners ("campaign is full") and the invite
      is not consumed; the DM cannot create invites beyond the number of free seats (open invites count)
- [x] <a id="ac-5-8"></a>**AC-5.8** The invite token is unguessable, is not derivable from the campaign, and the
      invite endpoint reveals nothing but the campaign name and DM name to a non-member
- [x] <a id="ac-5-9"></a>**AC-5.9** Invite list and the accept screen work on a phone and on desktop

### FR-6 Members and characters

A campaign lists its DM and players with the characters each brought. When joining, a player may bring one of their
existing characters, or create a new one through the existing creation flow and have it attached, or join without a
character and add one later. The DM may do the same for their own campaign (a character of their own besides the
players'). A character can be in several campaigns, and a player can have several characters in the
same campaign. Characters always stay owned by their player. A player can leave a campaign; the DM can remove a
player. In both cases the player's characters stay with them and keep working normally, just no longer linked to the
campaign. A player's characters in a campaign are visible to the DM and the other players by name, class and level
(read-only); full sheet access stays with the owner.

- [x] <a id="ac-6-1"></a>**AC-6.1** When accepting an invite the player can pick one of their existing characters, start
      the creation flow for a new one, or skip
- [x] <a id="ac-6-2"></a>**AC-6.2** A member can later attach or detach their own characters from the campaign
- [x] <a id="ac-6-3"></a>**AC-6.3** A character can belong to several campaigns; a character belongs to a campaign
      only through its owner (no one can attach another user's character)
- [x] <a id="ac-6-4"></a>**AC-6.4** The DM can bring or create a character in their own campaign, like a player; it
      does not count towards the 8-player limit
- [x] <a id="ac-6-10"></a>**AC-6.10** A player who left or was removed loses access to the campaign, its story and
      notes at once
- [x] <a id="ac-6-11"></a>**AC-6.11** The members tab lists the DM and each player with their characters (name, class,
      level) and opens nothing beyond that for other members' characters
- [x] <a id="ac-6-5"></a>**AC-6.5** A player can leave a campaign; their characters stay theirs and fully usable
      (shop, level up, PDF and so on) and no longer show a campaign link
- [x] <a id="ac-6-6"></a>**AC-6.6** The DM can remove a player, with the same effect on the characters as AC-6.5
- [x] <a id="ac-6-7"></a>**AC-6.7** A removed or left player can be invited again with a new invite
- [x] <a id="ac-6-8"></a>**AC-6.8** A character's page shows the campaigns it is part of (name, link) if any
- [x] <a id="ac-6-9"></a>**AC-6.9** Leave and remove ask for confirmation and are not available while Archived

### FR-7 DM handover

If the DM has to stop, the DM proposes the DM role to one player of the campaign. The proposed player sees the proposal
in the app and accepts or declines. Only one proposal is pending per campaign; the DM can withdraw it before it is
answered. When accepted, the proposed player becomes DM and the old DM becomes a player of the campaign. Nothing of the
story changes hands in any way except that the new DM now manages it.

- [x] <a id="ac-7-1"></a>**AC-7.1** The DM can propose the handover to one player of the same
      campaign; proposing to a non-member or to oneself is refused
- [x] <a id="ac-7-2"></a>**AC-7.2** Only one proposal is pending per campaign; a new one can only be made after the old
      one is withdrawn, declined or accepted
- [x] <a id="ac-7-3"></a>**AC-7.3** The proposed player sees the pending proposal (campaign page and campaign list) and
      can accept or decline; nobody else can answer it
- [x] <a id="ac-7-4"></a>**AC-7.4** The DM can withdraw a pending proposal
- [x] <a id="ac-7-5"></a>**AC-7.5** On acceptance the proposed player is DM, the old DM is a player, and there is always
      exactly one DM; the old DM's own notes, private notes and characters stay, and a character the old DM had in the
      campaign stays in it as a player's character; the new DM's character stays too
- [x] <a id="ac-7-6"></a>**AC-7.6** After acceptance the old DM can no longer use DM actions or see DM-only entries
- [x] <a id="ac-7-7"></a>**AC-7.7** The old DM's invites and any pending proposal are void after the handover; the new
      DM creates new invites
- [x] <a id="ac-7-8"></a>**AC-7.8** A proposal is not possible while Archived; a pending proposal is withdrawn
      automatically if the campaign is archived or the proposed player leaves or is removed

### FR-8 Deleting a campaign

The DM can delete a campaign, only after it is archived, and after a confirmation that names the campaign. Deleting is
permanent: story, notes, invites and memberships are removed and the campaign disappears for everyone, players
included (to look back at a finished campaign, archive it instead). The characters of all players stay with their
owners and keep working.

- [x] <a id="ac-8-1"></a>**AC-8.1** Only the DM can delete a campaign, only while it is Archived, after typing its name
- [x] <a id="ac-8-2"></a>**AC-8.2** Deleting a campaign never deletes or changes a character beyond removing its link to
      the campaign
- [x] <a id="ac-8-3"></a>**AC-8.3** Open invites and a pending handover proposal of a deleted campaign stop working
- [x] <a id="ac-8-4"></a>**AC-8.4** After a delete the campaign, its entries and notes (also private ones) are gone for
      everyone and the list no longer shows it

### FR-9 Access

Everything above is checked on the server, not only hidden in the UI.

- [x] <a id="ac-9-1"></a>**AC-9.1** Every campaign endpoint requires a signed-in user; anonymous requests get 401
- [x] <a id="ac-9-2"></a>**AC-9.2** Only the DM can edit the campaign, change its status, write or delete entries, manage
      invites, remove players, propose a handover and delete it; others get 403
- [x] <a id="ac-9-3"></a>**AC-9.3** Only members can read a campaign, its entries, notes and member list; a non-member
      gets 404 (the campaign's existence is not revealed)
- [x] <a id="ac-9-4"></a>**AC-9.4** The role is derived from the current membership on every request, so a removed
      player or the old DM lose access at once
- [x] <a id="ac-9-5"></a>**AC-9.5** A user cannot attach another user's character, and cannot use ids of another campaign
      in a request to reach its data
- [x] <a id="ac-9-6"></a>**AC-9.6** Existing character endpoints are unchanged: a campaign gives the DM no access to a
      player's character (003 adds the DM actions)

### FR-10 Private notes

Every member, the DM included, has a private note section in a campaign: notes only the author can see, for their own
reminders (what my character wants, names to remember). It is separate from the notes on story entries
([FR-4](#fr-4-notes)).

- [x] <a id="ac-10-1"></a>**AC-10.1** A member can create, edit and delete private notes in a campaign they belong to
- [x] <a id="ac-10-2"></a>**AC-10.2** A private note is visible only to its author; the API never returns it to anyone
      else, the DM included
- [x] <a id="ac-10-3"></a>**AC-10.3** Private notes stay with their author after a handover; they are gone when the
      author leaves or is removed (no access) and when the campaign is deleted
- [x] <a id="ac-10-4"></a>**AC-10.4** While Archived, private notes are readable but not editable
- [x] <a id="ac-10-5"></a>**AC-10.5** The private notes section is easy to reach on a phone and on desktop

### FR-11 Account deletion

A user who is DM of any campaign cannot delete their account. The app tells them which campaigns block it, and they
have to hand the DM role over for each ([FR-7](#fr-7-dm-handover); the receiving player has to accept) or delete the
campaign ([FR-8](#fr-8-deleting-a-campaign)) first.

- [x] <a id="ac-11-1"></a>**AC-11.1** Deleting an account is refused while the user is DM of at least one campaign, and
      the message lists those campaigns
- [x] <a id="ac-11-2"></a>**AC-11.2** Once the user is DM of no campaign (handed over, accepted, or deleted) the deletion
      is possible as before
- [x] <a id="ac-11-3"></a>**AC-11.3** A pending, not yet accepted handover still blocks the deletion

## Out of scope

- Level-up gating by the DM and DM-granted feats, extra spell slots, martial points and text-only features
  (spec 003)
- Campaign-only custom items and spells, import and export of them, and DM management of shop prices (spec 004)
- DM access to a player's full character sheet, editing or rolling for characters
- Dice rolling, initiative, maps, combat tracking, chat
- Real-time updates and notifications of any kind (the page shows current data when opened or refreshed; only the usual
  saved and error feedback)
- Limits on text lengths and on the number of campaigns (only the 8-player limit stays)
- In-world dates for story entries
- Rich text, images or attachments in entries and notes
- More than one DM per campaign (co-DMs)
- Sending invites by e-mail from the app (the DM shares the link by hand)
- Public (anonymous) or search-listed campaigns

## Open questions

- None

## Decided

Answered by the user: archived campaigns stay readable by members ([AC-2.6](#ac-2-6)); account deletion is blocked
while DM; no length or count limits; the DM may play in their own campaign; no notifications; private notes exist; real
dates only; invite expiry 1 / 7 / 30 days, 7 by default. Assumptions accepted by the user:

- A player who left or was removed loses access to the campaign (their characters stay and work). Deleting a campaign
  is permanent and removes it for everyone, and is only offered once it is Archived.
- "Private" notes are visible only to their author, not even to the DM; one private note section per member and
  campaign, separate from the notes on story entries. They are deleted when the author leaves, is removed or the
  campaign is deleted.
