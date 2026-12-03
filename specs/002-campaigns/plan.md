# Campaigns, stories and invites: plan

Status: Done

Detailed: [Spec](spec.md) · [Plan](plan.md) · [Tasks](tasks.md) — Readable: [Spec](spec-humanreadable.md) · [Plan](plan-humanreadable.md) · [Tasks](tasks-humanreadable.md)

## Decisions

- **Seed and PDF are not touched.** Campaigns are user data, not rules data, and nothing is printed.
- **The DM is a column, players are rows.** `Campaign.DmUserId` names the one DM, so "exactly one DM" cannot break
  ([AC-7.5](spec.md#ac-7-5)). `CampaignMember` rows are the players only; the 8-player limit counts them
  ([AC-5.7](spec.md#ac-5-7)). A handover swaps the column and the rows in one transaction.
- **The role is looked up on every request** (`ICampaignAccess`), never taken from the token
  ([AC-9.4](spec.md#ac-9-4)). A non-member gets 404, a member without the right role gets 403
  ([AC-9.2](spec.md#ac-9-2), [AC-9.3](spec.md#ac-9-3)).
- **Services in `Engine/Library/Campaigns`, one per area**, each with an interface, all using `TableTopSheetsContext`
  and `ICurrentUser` like `CharacterService`. Small services keep every method within the complexity limits
  (cognitive 10, cyclomatic 11).
- **Errors:** state conflicts (archived, full, used invite, wrong status transition) reuse `RuleViolationException`
  (422). New `CampaignNotFoundException` (404) and `CampaignForbiddenException` (403) are mapped in
  `ApiExceptionHandler`.
- **Invite token:** 32 random bytes, base64url, shown once when the invite is created. Only its SHA-256 is stored, so
  the database cannot leak working links ([AC-5.8](spec.md#ac-5-8)). The DM's list shows status, dates and a short
  label, not the link; a lost link is revoked and recreated. The invite status (open, used, expired, revoked) is
  derived from `UsedAt`, `RevokedAt` and `ExpiresAt`.
- **Handover proposal** is one row per campaign (unique `CampaignId`): pending exists while the row exists; accept,
  decline and withdraw delete it ([AC-7.2](spec.md#ac-7-2)).
- **Characters stay untouched** ([AC-9.6](spec.md#ac-9-6)): the link is a join table `CampaignCharacter`; no change to
  `Character` and its endpoints. The campaigns of a character come from a new endpoint.
- **Delete is a hard delete** with cascades from the campaign to every child. Leaving or removing a player deletes
  their `CampaignCharacter` and `PrivateNote` rows; their notes on entries stay, labelled with the author's name
  ([AC-10.3](spec.md#ac-10-3)).
- **Account deletion is new** (`DELETE /api/users/me`, decided with the user): it deletes the user and the user's
  characters, and is refused while the user is DM of a campaign ([FR-11](spec.md#fr-11-account-deletion)). Notes and
  memberships of the deleted user cascade.
- **Text is plain text everywhere**; React renders it escaped, `white-space: pre-wrap` keeps line breaks
  ([AC-3.3](spec.md#ac-3-3), [AC-3.5](spec.md#ac-3-5)).
- **No paging in 002:** no limits on campaigns or entries were asked for; lists return everything and can be paged
  later.

## Persistence

Files: `Common/Enum/Campaign`, `Persistence/Library/Entity/Campaigns`, `Persistence/Library/Configuration`,
`Persistence/Sqlite/Migrations`, `Persistence/Postgresql/Migrations`

Covers [FR-1](spec.md#fr-1-campaigns) to [FR-8](spec.md#fr-8-deleting-a-campaign),
[FR-10](spec.md#fr-10-private-notes) · Tasks [T-1](tasks.md#t-1) to [T-4](tasks.md#t-4)

- **Enums** ([T-1](tasks.md#t-1)): `CampaignStatusEnum` (Draft, Active, Archived), `CampaignRoleEnum` (Dm, Player),
  `InviteStatusEnum` (Open, Used, Expired, Revoked).
- **Entities** ([T-2](tasks.md#t-2)), one file each:

  | Entity             | Columns                                                                                            |
  |--------------------|----------------------------------------------------------------------------------------------------|
  | `Campaign`         | Id, Name, Description, Status, DmUserId, CreatedAt                                                 |
  | `CampaignMember`   | Id, CampaignId, UserId, JoinedAt (unique CampaignId + UserId)                                      |
  | `CampaignCharacter`| Id, CampaignId, CharacterId (unique pair)                                                          |
  | `StoryEntry`       | Id, CampaignId, Date (`DateOnly`), Title, Text, DmOnly, CreatedAt, UpdatedAt                       |
  | `EntryNote`        | Id, StoryEntryId, AuthorId, Text, CreatedAt, UpdatedAt                                             |
  | `PrivateNote`      | Id, CampaignId, AuthorId, Text, CreatedAt, UpdatedAt                                               |
  | `CampaignInvite`   | Id, CampaignId, TokenHash (unique), CreatedById, CreatedAt, ExpiresAt, RevokedAt, UsedAt, UsedById |
  | `HandoverProposal` | Id, CampaignId (unique), ToUserId, CreatedAt                                                       |

- **Configuration** ([T-3](tasks.md#t-3)): one `IEntityTypeConfiguration` per entity, `DbSet`s on
  `TableTopSheetsContext`. Delete behavior: everything below a campaign cascades; `Campaign.DmUserId` is `Restrict`
  (the account guard stops the delete first, [FR-11](spec.md#fr-11-account-deletion)); members, notes, private notes
  and proposals cascade from `User`; `CampaignCharacter` cascades from both `Campaign` and `Character`; `UsedById` and
  `CreatedById` are plain ids without a foreign key, so an invite's history survives a deleted user. Text columns have
  no length limit ([AC-1.4](spec.md#ac-1-4)); `Name` is required and not blank. Indexes on `CampaignId`, `UserId` and
  `TokenHash`.
- **Migrations** ([T-4](tasks.md#t-4)) for Sqlite and Postgresql with the existing design-time factories; the Postgres
  `DateOnly` and the Sqlite equivalent are covered by the provider defaults.

## Engine

Files: `Engine/Library/Campaigns`

Covers [FR-1](spec.md#fr-1-campaigns) to [FR-11](spec.md#fr-11-account-deletion) · Tasks [T-5](tasks.md#t-5) to
[T-14](tasks.md#t-14)

- **Access** ([T-5](tasks.md#t-5)): `ICampaignAccess` loads a campaign with the current user's role (`Dm`, `Player` or
  none → 404) and offers `RequireDm`, `RequireMember` and `RequireWritable` (refuses Archived, 422 with "the campaign
  is archived"). Every other service starts with it; it is the single place for [FR-9](spec.md#fr-9-access).
- **`ICampaignService`** ([T-6](tasks.md#t-6)): list (as DM and as player, with status, role, pending proposal for the
  user), create, get (details, DM, players count), update, `Start`, `Archive`, `Reactivate`, `Delete`. Transitions are a
  small table (Draft→Active, Active→Archived, Archived→Active); archiving revokes every open invite by setting `RevokedAt`
  ([AC-2.4](spec.md#ac-2-4)) and withdraws a pending proposal
  ([AC-7.8](spec.md#ac-7-8)). Delete requires Archived and the DM ([AC-8.1](spec.md#ac-8-1)); the typed name is a
  UI confirmation only.
- **`IStoryService`** ([T-7](tasks.md#t-7)): list entries newest first (players never get `DmOnly` entries,
  filtered in the query, [AC-3.4](spec.md#ac-3-4)), create, update, delete, toggle DM-only. Writable in Draft and Active
  only.
- **`INoteService`** ([T-8](tasks.md#t-8)): add, edit, delete notes on an entry the user can see; edit own only; the DM
  deletes any ([AC-4.3](spec.md#ac-4-3), [AC-4.4](spec.md#ac-4-4)). Notes of a DM-only entry are invisible to players
  because the entry is.
- **`IPrivateNoteService`** ([T-9](tasks.md#t-9)): list, add, edit, delete for the current user only, every query
  filtered on `AuthorId`; readable while Archived ([AC-10.4](spec.md#ac-10-4)).
- **`IInviteService`** ([T-10](tasks.md#t-10)): create (1, 7 or 30 days; Active only; refuses when members + open
  invites ≥ 8), list, revoke, `Preview(token)` (hash lookup; names only while the invite is open, otherwise only the
  status), `Accept(token, characterId?)` in one transaction: re-checks status, expiry, capacity, "already member" (the
  invite is not consumed, [AC-5.6](spec.md#ac-5-6), [AC-5.7](spec.md#ac-5-7)), adds the member, marks the invite used,
  optionally attaches an owned character. Unknown token → 404.
- **`IMemberService`** ([T-11](tasks.md#t-11)): members with their characters (name, class, level through the existing
  summary projection), attach and detach own characters (owner check, [AC-6.3](spec.md#ac-6-3), [AC-9.5](spec.md#ac-9-5);
  the DM may attach their own), leave, remove (DM only). Leaving or removing deletes the player's campaign characters
  and private notes and withdraws a pending proposal addressed to them. Campaigns of a character for the character page
  ([AC-6.8](spec.md#ac-6-8)).
- **`IHandoverService`** ([T-12](tasks.md#t-12)): propose (member, not self, nothing pending, not Archived), withdraw,
  accept, decline. Accept in one transaction: the proposed player's `CampaignMember` row is removed, the old DM gets
  one, `DmUserId` changes, open invites are revoked and the proposal is deleted ([AC-7.5](spec.md#ac-7-5),
  [AC-7.7](spec.md#ac-7-7)).
- **`IAccountService`** ([T-13](tasks.md#t-13)): `Delete()` collects the campaigns where the user is DM; if any, throws
  `RuleViolationException` listing their names ([AC-11.1](spec.md#ac-11-1), a pending proposal does not change this,
  [AC-11.3](spec.md#ac-11-3)); otherwise deletes the user (cascades do the rest, characters included).
- **Registration** ([T-14](tasks.md#t-14)): all services are `AddScoped<I…, …>()` in `Program.cs`.

## API

Files: `Api/Library/Contracts`, `Mapping`, `Endpoints`, `Errors`

Covers [FR-1](spec.md#fr-1-campaigns) to [FR-11](spec.md#fr-11-account-deletion) · Tasks [T-15](tasks.md#t-15) to
[T-22](tasks.md#t-22)

All groups use `RequireUser()` (401, [AC-9.1](spec.md#ac-9-1)) and document 403/404/422. Routes:

| Area      | Routes                                                                                                                                         |
|-----------|------------------------------------------------------------------------------------------------------------------------------------------------|
| Campaigns | `GET/POST /api/campaigns`, `GET/PATCH/DELETE /api/campaigns/{id}`, `POST /api/campaigns/{id}/start`, `/archive`, `/reactivate`                 |
| Story     | `GET/POST /api/campaigns/{id}/entries`, `PATCH/DELETE …/entries/{entryId}`                                                                     |
| Notes     | `POST …/entries/{entryId}/notes`, `PATCH/DELETE …/notes/{noteId}`; private: `GET/POST …/private-notes`, `PATCH/DELETE …/private-notes/{noteId}` |
| Invites   | `GET/POST …/invites`, `DELETE …/invites/{inviteId}`; `GET /api/invites/{token}`, `POST /api/invites/{token}/accept` (body: optional characterId) |
| Members   | `GET …/members`, `DELETE …/members/{userId}` (DM) and `DELETE …/members/me` (leave), `POST/DELETE …/characters/{characterId}`                  |
| Handover  | `POST …/handover` (body: toUserId), `DELETE …/handover` (withdraw), `POST …/handover/accept`, `POST …/handover/decline`                         |
| Character | `GET /api/characters/{id}/campaigns` (new; the existing character endpoints stay unchanged)                                                   |
| Account   | `DELETE /api/users/me`                                                                                                                         |

- **Contracts and mapper** ([T-15](tasks.md#t-15), [T-16](tasks.md#t-16)): one record per file; `CampaignMapper` maps
  entities to DTOs. The DTO never carries `DmOnly` entries for players, the token hash, or other users' private notes.
  The creation response of an invite carries the full URL path (`/invite/{token}`); the UI adds the origin.
- **Endpoints** ([T-17](tasks.md#t-17) to [T-21](tasks.md#t-21)): one file per area, thin: bind, call the service, map.
- **Errors** ([T-22](tasks.md#t-22)): `CampaignNotFoundException` → 404, `CampaignForbiddenException` → 403, mapped in
  `ApiExceptionHandler`; the 404 text is the same for "does not exist" and "not a member"
  ([AC-9.3](spec.md#ac-9-3)).

## UI

Files: `Ui/src/api`, `Ui/src/pages/campaigns`, `Ui/src/pages/account`, `Ui/src/app`

Covers [FR-1](spec.md#fr-1-campaigns) to [FR-8](spec.md#fr-8-deleting-a-campaign),
[FR-10](spec.md#fr-10-private-notes), [FR-11](spec.md#fr-11-account-deletion) · Tasks [T-23](tasks.md#t-23) to
[T-35](tasks.md#t-35)

- **API client** ([T-23](tasks.md#t-23)): `dtos/campaign.ts` and `intents/campaigns.ts` (one intent class per route, same
  style as `intents/characters.ts`), with intent tests.
- **Navigation and routes** ([T-24](tasks.md#t-24)): "Campaigns" in the main navigation (`AppShell`); routes
  `/campaigns`, `/campaigns/:id/:tab` (story, players, notes, settings), `/invite/:token`, `/account`. The invite route
  sits behind `RequireAuth`; `RequireAuth` has to send anonymous users to `/login` and return them to the original URL
  afterwards ([AC-5.5](spec.md#ac-5-5)); if it does not do that yet, it is extended here.
- **List** ([T-24](tasks.md#t-24)): cards on phones, table on desktop, role and status badges, a "handover offered"
  marker, a create dialog.
- **Campaign page** ([T-25](tasks.md#t-25)): tabs as a bottom/top tab bar on phones and the same tabs on desktop; the
  header shows name, status and, for the DM, the Start/Archive/Reactivate button. Archived shows a read-only banner and
  hides every edit control ([AC-2.3](spec.md#ac-2-3)).
- **Story** ([T-26](tasks.md#t-26), [T-27](tasks.md#t-27)): entries newest first, `pre-wrap` text, full-width editor
  sheet on phones, DM-only badge and toggle, notes under each entry with own-edit/DM-delete controls.
- **Private notes** ([T-28](tasks.md#t-28)): own tab, reachable in one tap on phone and desktop.
- **Players** ([T-29](tasks.md#t-29)): members with characters, leave, remove (confirm dialogs), attach/detach own
  characters, handover propose/withdraw for the DM and accept/decline for the proposed player
  ([T-33](tasks.md#t-33)).
- **Invites** ([T-30](tasks.md#t-30)): settings tab list with status, create dialog with 1/7/30 days, copy button and
  share sheet via `navigator.share` when available, revoke.
- **Accept page** ([T-31](tasks.md#t-31)): shows campaign and DM name, then "pick a character / create a new one /
  join without". Creating a new one opens the existing creator with `?campaign={id}`; when the creator finishes, the
  character is attached ([AC-6.1](spec.md#ac-6-1)).
- **Delete** ([T-32](tasks.md#t-32)): settings tab; only while Archived; confirmation dialog that requires the name.
- **Account** ([T-34](tasks.md#t-34)): `/account` with a delete button, showing the blocking campaigns from the 422
  answer ([AC-11.1](spec.md#ac-11-1)).
- **Character page** ([T-35](tasks.md#t-35)): the campaigns of a character as links on the settings page
  ([AC-6.8](spec.md#ac-6-8)).
- Style: single quotes, arrow functions, `else` on its own line, chopped long calls, 2-space indent (global rules);
  `pnpm lint` and `pnpm format` run after editing.

## Tests

Covers all FRs · Tasks [T-36](tasks.md#t-36) to [T-43](tasks.md#t-43)

- **Engine** (`Engine/Tests`, same style as the existing service tests, in-memory Sqlite): per service, with a role
  matrix (anonymous is not possible here; DM, player, outsider) and the state matrix (Draft, Active, Archived). Key
  cases: DM-only entry hidden from players, note edit by non-author refused, invite used twice, expired and revoked
  invites, 8th and 9th player, already-member join not consuming the invite, leave/remove keeping characters, handover
  swap and voided invites, archive revoking invites, delete cascade leaving characters, account delete blocked while DM
  (also with a pending proposal).
- **API/mapper** (`Api/Tests`, with `ApiFactory`): 401/403/404 per route, DM-only entries and private notes never in
  responses, invite token not in any list, the invite preview of a non-member shows only the two names, character
  endpoints unchanged ([AC-9.6](spec.md#ac-9-6)).
- **UI** (vitest): intent paths and bodies, helper functions (invite status label, role/status badges, read-only
  rules). The pages are checked manually.
- **Manual check** ([T-44](tasks.md#t-44)) on phone width and desktop, two accounts: create, start, invite, join with an
  existing and a new character, story and notes, DM-only, private notes, handover, leave, remove, archive and look
  back, delete, account deletion blocked and allowed.

## Risks

- **Many small services and routes** are a lot of surface; the access service and the role/state test matrix keep the
  rules in one place.
- **Invite races:** two people opening one link at the same time; accept is one transaction with a check on `UsedAt`
  and a unique member row, the loser gets "already used".
- **Handover inside one transaction** (rows swapped); a failed step must not leave zero or two DMs; the swap is one
  `SaveChanges`, so it is atomic, and tests assert exactly one DM afterwards (a forced-failure test is not written,
  accepted at review).
- **Account deletion is new** and destructive (characters go too); the guard and confirmation are the only protection,
  and the ask was only for the guard, so the UI confirms by typing the user name.
- **Creator integration** (attach after creating a character) touches the existing creator; the change stays a small
  query parameter and one extra call after the last step.
- **Postgres and Sqlite differences** in the new migrations (`DateOnly`, cascades); the migrations are generated and
  checked for both providers.
