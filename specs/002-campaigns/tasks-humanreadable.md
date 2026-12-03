# Campaigns, stories and invites: steps

Status: Done · Progress: 45 / 45

Detailed: [Spec](spec.md) · [Plan](plan.md) · [Tasks](tasks.md) — Readable: [Spec](spec-humanreadable.md) · [Plan](plan-humanreadable.md) · [Tasks](tasks-humanreadable.md)

## Step 1: Database (4 / 4)

- [x] [T-1](tasks.md#t-1) Add the enums for campaign status, role and invite status
- [x] [T-2](tasks.md#t-2) Add the entities for campaigns, players, character links, entries, notes, private notes, invites and handover
- [x] [T-3](tasks.md#t-3) Configure the tables, indexes and what gets deleted together
- [x] [T-4](tasks.md#t-4) Create the migrations for Sqlite and Postgresql

## Step 2: Services (10 / 10)

- [x] [T-5](tasks.md#t-5) One place that finds your role in a campaign and checks the status
- [x] [T-6](tasks.md#t-6) Campaign service: create, change, start, archive, reactivate, delete
- [x] [T-7](tasks.md#t-7) Story service: entries, DM-only
- [x] [T-8](tasks.md#t-8) Notes on entries
- [x] [T-9](tasks.md#t-9) Private notes
- [x] [T-10](tasks.md#t-10) Invites: create, list, revoke, preview, accept
- [x] [T-11](tasks.md#t-11) Members and characters: attach, detach, leave, remove
- [x] [T-12](tasks.md#t-12) DM handover
- [x] [T-13](tasks.md#t-13) Account deletion with the DM guard
- [x] [T-14](tasks.md#t-14) Register the services

## Step 3: API (8 / 8)

- [x] [T-15](tasks.md#t-15) Request and answer records
- [x] [T-16](tasks.md#t-16) Mapper that never leaks DM-only entries or other people's private notes
- [x] [T-17](tasks.md#t-17) Campaign routes
- [x] [T-18](tasks.md#t-18) Story, notes and private notes routes
- [x] [T-19](tasks.md#t-19) Invite routes
- [x] [T-20](tasks.md#t-20) Member, character and "campaigns of a character" routes
- [x] [T-21](tasks.md#t-21) Handover routes and account deletion
- [x] [T-22](tasks.md#t-22) Error answers: 404 for strangers, 403 for players doing DM things

## Step 4: Web app (13 / 13)

- [x] [T-23](tasks.md#t-23) API client for campaigns, with tests
- [x] [T-24](tasks.md#t-24) Navigation, routes, sign-in and back, campaign list and create dialog
- [x] [T-25](tasks.md#t-25) Campaign page: tabs, status, lifecycle buttons, read-only banner, settings
- [x] [T-26](tasks.md#t-26) Story tab and entry editor
- [x] [T-27](tasks.md#t-27) Notes under entries
- [x] [T-28](tasks.md#t-28) Private notes tab
- [x] [T-29](tasks.md#t-29) Players tab: members, characters, leave, remove
- [x] [T-30](tasks.md#t-30) Invites: create with expiry, copy and share, revoke
- [x] [T-31](tasks.md#t-31) Invite page: choose, create or skip a character
- [x] [T-32](tasks.md#t-32) Delete a campaign with name confirmation
- [x] [T-33](tasks.md#t-33) Handover buttons for DM and proposed player
- [x] [T-34](tasks.md#t-34) Account page with delete
- [x] [T-35](tasks.md#t-35) Campaigns shown on the character page

## Step 5: Tests (8 / 8)

- [x] [T-36](tasks.md#t-36) to [T-39](tasks.md#t-39) Service tests: campaigns and access, story and notes, invites, members and handover and account
- [x] [T-40](tasks.md#t-40) to [T-42](tasks.md#t-42) API tests: campaigns, story and notes, invites and members and handover and account
- [x] [T-43](tasks.md#t-43) UI helper tests, lint, format, build, clean solution build

## Step 6: Check and finish (2 / 2)

- [x] [T-44](tasks.md#t-44) Manual check on phone and desktop with two accounts
- [x] [T-45](tasks.md#t-45) Review approved, tester has nothing open, spec and plan set to Done
