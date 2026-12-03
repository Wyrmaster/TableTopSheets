# Campaigns, stories and invites: tasks

Status: Done

Detailed: [Spec](spec.md) · [Plan](plan.md) · [Tasks](tasks.md) — Readable: [Spec](spec-humanreadable.md) · [Plan](plan-humanreadable.md) · [Tasks](tasks-humanreadable.md)

Rules for every task: builds with 0 warnings and 0 errors, cognitive complexity at most 10 and cyclomatic complexity at
most 11 per method, one type per file, an interface for every service, 2-space indent, the global style rules for
C# and TypeScript. Tasks marked **parallel** touch separate files and may go to sub-developers once their prerequisite
is done.

## Step 1: Persistence ([plan](plan.md#persistence))

- [x] <a id="t-1"></a>**T-1** Enums `CampaignStatusEnum`, `CampaignRoleEnum`, `InviteStatusEnum` in `Common/Enum/Campaign` ([FR-2](spec.md#fr-2-lifecycle), [FR-5](spec.md#fr-5-invites))
- [x] <a id="t-2"></a>**T-2** Entities `Campaign`, `CampaignMember`, `CampaignCharacter`, `StoryEntry`, `EntryNote`, `PrivateNote`, `CampaignInvite`, `HandoverProposal` ([FR-1](spec.md#fr-1-campaigns), [FR-3](spec.md#fr-3-story-entries) to [FR-7](spec.md#fr-7-dm-handover), [FR-10](spec.md#fr-10-private-notes))
- [x] <a id="t-3"></a>**T-3** Entity configurations, indexes, delete behavior and `DbSet`s ([FR-8](spec.md#fr-8-deleting-a-campaign), [AC-1.4](spec.md#ac-1-4), [AC-6.5](spec.md#ac-6-5), [AC-8.4](spec.md#ac-8-4))
- [x] <a id="t-4"></a>**T-4** Migrations for Sqlite and Postgresql, checked on both ([FR-1](spec.md#fr-1-campaigns) to [FR-8](spec.md#fr-8-deleting-a-campaign))

## Step 2: Engine services ([plan](plan.md#engine))

- [x] <a id="t-5"></a>**T-5** `ICampaignAccess` with role lookup, `RequireDm`, `RequireMember`, `RequireWritable`; `CampaignNotFoundException`, `CampaignForbiddenException` ([FR-9](spec.md#fr-9-access), [AC-2.3](spec.md#ac-2-3), [AC-9.4](spec.md#ac-9-4)). Prerequisite of T-6 to T-13
- [x] <a id="t-6"></a>**T-6** `ICampaignService`: list, create, get, update, start, archive, reactivate, delete; archive revokes invites and withdraws a proposal ([FR-1](spec.md#fr-1-campaigns), [FR-2](spec.md#fr-2-lifecycle), [FR-8](spec.md#fr-8-deleting-a-campaign)) — parallel
- [x] <a id="t-7"></a>**T-7** `IStoryService`: entries newest first, create, update, delete, DM-only filter in the query ([FR-3](spec.md#fr-3-story-entries)) — parallel
- [x] <a id="t-8"></a>**T-8** `INoteService`: notes on entries with own-edit and DM-delete rules ([FR-4](spec.md#fr-4-notes)) — parallel
- [x] <a id="t-9"></a>**T-9** `IPrivateNoteService`: author-only private notes ([FR-10](spec.md#fr-10-private-notes)) — parallel
- [x] <a id="t-10"></a>**T-10** `IInviteService`: create (1/7/30 days, hashed token), list, revoke, preview, accept ([FR-5](spec.md#fr-5-invites), [AC-5.6](spec.md#ac-5-6), [AC-5.7](spec.md#ac-5-7), [AC-5.8](spec.md#ac-5-8)) — parallel
- [x] <a id="t-11"></a>**T-11** `IMemberService`: members with characters, attach, detach, leave, remove, campaigns of a character ([FR-6](spec.md#fr-6-members-and-characters)) — parallel
- [x] <a id="t-12"></a>**T-12** `IHandoverService`: propose, withdraw, accept, decline, in one transaction ([FR-7](spec.md#fr-7-dm-handover)) — parallel
- [x] <a id="t-13"></a>**T-13** `IAccountService`: delete the account, refused while DM of a campaign ([FR-11](spec.md#fr-11-account-deletion)) — parallel
- [x] <a id="t-14"></a>**T-14** Register the services in `Program.cs` ([FR-9](spec.md#fr-9-access))

## Step 3: API ([plan](plan.md#api))

- [x] <a id="t-15"></a>**T-15** Contract records (one file each) for campaigns, entries, notes, invites, members, handover, character campaigns ([FR-1](spec.md#fr-1-campaigns) to [FR-7](spec.md#fr-7-dm-handover), [FR-10](spec.md#fr-10-private-notes)). Prerequisite of T-16 to T-21
- [x] <a id="t-16"></a>**T-16** `CampaignMapper`: no DM-only entries or foreign private notes in any DTO ([AC-3.4](spec.md#ac-3-4), [AC-10.2](spec.md#ac-10-2), [AC-5.8](spec.md#ac-5-8))
- [x] <a id="t-17"></a>**T-17** `CampaignEndpoints`: list, create, get, update, start, archive, reactivate, delete ([FR-1](spec.md#fr-1-campaigns), [FR-2](spec.md#fr-2-lifecycle), [FR-8](spec.md#fr-8-deleting-a-campaign), [AC-9.1](spec.md#ac-9-1), [AC-9.2](spec.md#ac-9-2)) — parallel
- [x] <a id="t-18"></a>**T-18** `StoryEndpoints`: entries, notes, private notes ([FR-3](spec.md#fr-3-story-entries), [FR-4](spec.md#fr-4-notes), [FR-10](spec.md#fr-10-private-notes)) — parallel
- [x] <a id="t-19"></a>**T-19** `InviteEndpoints`: campaign invites, `GET /api/invites/{token}`, accept ([FR-5](spec.md#fr-5-invites)) — parallel
- [x] <a id="t-20"></a>**T-20** `MemberEndpoints`: members, leave, remove, attach and detach characters, `GET /api/characters/{id}/campaigns` ([FR-6](spec.md#fr-6-members-and-characters), [AC-6.8](spec.md#ac-6-8), [AC-9.6](spec.md#ac-9-6)) — parallel
- [x] <a id="t-21"></a>**T-21** `HandoverEndpoints` and `DELETE /api/users/me` ([FR-7](spec.md#fr-7-dm-handover), [FR-11](spec.md#fr-11-account-deletion)) — parallel
- [x] <a id="t-22"></a>**T-22** `ApiExceptionHandler`: 404 and 403 for the campaign exceptions, same 404 text for missing and not-a-member ([AC-9.2](spec.md#ac-9-2), [AC-9.3](spec.md#ac-9-3))

## Step 4: Web app ([plan](plan.md#ui))

- [x] <a id="t-23"></a>**T-23** `dtos/campaign.ts` and `intents/campaigns.ts` with intent tests; regenerate/update `index.ts` ([FR-1](spec.md#fr-1-campaigns) to [FR-11](spec.md#fr-11-account-deletion)). Prerequisite of T-24 to T-35
- [x] <a id="t-24"></a>**T-24** Navigation entry, routes, `RequireAuth` return-to-URL, campaigns list and create dialog ([FR-1](spec.md#fr-1-campaigns), [AC-1.5](spec.md#ac-1-5), [AC-5.5](spec.md#ac-5-5))
- [x] <a id="t-25"></a>**T-25** Campaign page with tabs, status badge, lifecycle buttons, read-only banner and settings (name, description) ([FR-2](spec.md#fr-2-lifecycle), [AC-1.3](spec.md#ac-1-3), [AC-2.3](spec.md#ac-2-3), [AC-2.5](spec.md#ac-2-5), [AC-2.6](spec.md#ac-2-6))
- [x] <a id="t-26"></a>**T-26** Story tab: entries, editor, DM-only toggle ([FR-3](spec.md#fr-3-story-entries), [AC-3.6](spec.md#ac-3-6))
- [x] <a id="t-27"></a>**T-27** Notes under entries ([FR-4](spec.md#fr-4-notes))
- [x] <a id="t-28"></a>**T-28** Private notes tab ([FR-10](spec.md#fr-10-private-notes), [AC-10.5](spec.md#ac-10-5))
- [x] <a id="t-29"></a>**T-29** Players tab: members, characters, leave, remove, attach and detach ([FR-6](spec.md#fr-6-members-and-characters))
- [x] <a id="t-30"></a>**T-30** Invites in the settings tab: list, create with expiry choice, copy and share, revoke ([FR-5](spec.md#fr-5-invites), [AC-5.1](spec.md#ac-5-1), [AC-5.9](spec.md#ac-5-9))
- [x] <a id="t-31"></a>**T-31** Invite accept page with character choice and creator hand-off (`?campaign=`, attach after creation) ([AC-5.6](spec.md#ac-5-6), [AC-5.7](spec.md#ac-5-7), [AC-6.1](spec.md#ac-6-1))
- [x] <a id="t-32"></a>**T-32** Delete campaign with name confirmation ([FR-8](spec.md#fr-8-deleting-a-campaign), [AC-8.1](spec.md#ac-8-1))
- [x] <a id="t-33"></a>**T-33** Handover: propose, withdraw, accept, decline, marker on the list ([FR-7](spec.md#fr-7-dm-handover), [AC-7.3](spec.md#ac-7-3))
- [x] <a id="t-34"></a>**T-34** Account page with delete and the list of blocking campaigns ([FR-11](spec.md#fr-11-account-deletion))
- [x] <a id="t-35"></a>**T-35** Campaigns of a character on the character settings page ([AC-6.8](spec.md#ac-6-8))

## Step 5: Tests

- [x] <a id="t-36"></a>**T-36** Engine tests: access, campaign service, lifecycle, delete ([FR-1](spec.md#fr-1-campaigns), [FR-2](spec.md#fr-2-lifecycle), [FR-8](spec.md#fr-8-deleting-a-campaign), [FR-9](spec.md#fr-9-access)) — parallel with T-37 to T-39
- [x] <a id="t-37"></a>**T-37** Engine tests: story, notes, private notes ([FR-3](spec.md#fr-3-story-entries), [FR-4](spec.md#fr-4-notes), [FR-10](spec.md#fr-10-private-notes))
- [x] <a id="t-38"></a>**T-38** Engine tests: invites, including used, expired, revoked, full and already-member ([FR-5](spec.md#fr-5-invites))
- [x] <a id="t-39"></a>**T-39** Engine tests: members, characters, handover, account deletion ([FR-6](spec.md#fr-6-members-and-characters), [FR-7](spec.md#fr-7-dm-handover), [FR-11](spec.md#fr-11-account-deletion))
- [x] <a id="t-40"></a>**T-40** API tests: campaigns and lifecycle, 401/403/404 per route, delete ([FR-1](spec.md#fr-1-campaigns), [FR-2](spec.md#fr-2-lifecycle), [FR-8](spec.md#fr-8-deleting-a-campaign), [FR-9](spec.md#fr-9-access))
- [x] <a id="t-41"></a>**T-41** API tests: story, notes, private notes, nothing leaking to players or other users ([FR-3](spec.md#fr-3-story-entries), [FR-4](spec.md#fr-4-notes), [FR-10](spec.md#fr-10-private-notes))
- [x] <a id="t-42"></a>**T-42** API tests: invites, members, handover, account deletion, character endpoints unchanged ([FR-5](spec.md#fr-5-invites) to [FR-7](spec.md#fr-7-dm-handover), [FR-11](spec.md#fr-11-account-deletion), [AC-9.6](spec.md#ac-9-6))
- [x] <a id="t-43"></a>**T-43** UI tests for helpers, `pnpm lint`, `pnpm format`, `pnpm build`, and a clean solution build (0 warnings, 0 errors)

## Step 6: Review and acceptance

- [x] <a id="t-44"></a>**T-44** Manual check of app on phone width and desktop with two accounts, following the list in the plan ([FR-1](spec.md#fr-1-campaigns) to [FR-11](spec.md#fr-11-account-deletion))
- [x] <a id="t-45"></a>**T-45** Reviewer approval and Tester pass without open blocking findings; all acceptance criteria ticked in `spec.md`, status of spec and plan set to Done
