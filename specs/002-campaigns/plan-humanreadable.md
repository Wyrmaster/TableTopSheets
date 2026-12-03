# Campaigns, stories and invites: how it is built

Status: Done

Detailed: [Spec](spec.md) · [Plan](plan.md) · [Tasks](tasks.md) — Readable: [Spec](spec-humanreadable.md) · [Plan](plan-humanreadable.md) · [Tasks](tasks-humanreadable.md)

Details: [plan.md](plan.md)

## The main ideas

- Campaigns are user data, so the rules data (Seed) and the PDF are not touched. ([Decisions](plan.md#decisions))
- A campaign knows its one DM directly, and the players are a list. A handover swaps the two in one step, so there is
  never no DM or two DMs.
- The server looks up your role in the campaign on every request. A stranger gets "not found", a player trying a DM
  action gets "not allowed".
- An invite link contains a random secret. The database only keeps a fingerprint of it, so a leaked database does not
  leak working links. The DM sees the link once, when creating it.
- Characters are not changed. A separate link table says which character is in which campaign.
- Deleting a campaign removes everything in it for good; characters stay with their owners.
- Account deletion is new in this feature: it deletes the user and their characters, and is refused while the user is
  DM of a campaign.

## Database ([details](plan.md#persistence))

New tables for campaigns, players, character links, story entries, notes on entries, private notes, invites and handover
proposals. Everything below a campaign is deleted with it. Two migrations, one for Sqlite and one for Postgresql.

## Engine ([details](plan.md#engine))

Several small services, each with one job: one place that checks the role and the campaign status, then campaigns and
their status, story entries, notes, private notes, invites, members and characters, handover, and account deletion.
DM-only entries are filtered out in the database query for players, not just hidden later.

## API ([details](plan.md#api))

New routes under `/api/campaigns`, plus `/api/invites/{token}`, the campaigns of a character, and
`DELETE /api/users/me`. Every route needs a sign-in. The existing character routes do not change.

## Web app ([details](plan.md#ui))

A Campaigns entry in the navigation, a list (cards on the phone, table on desktop), a campaign page with tabs (Story,
Players, Private notes, Settings), an invite page that sends you to sign-in and back, a character choice when joining,
handover buttons, and an account page with the delete button.

## Tests and checks ([details](plan.md#tests))

Engine tests for every rule and for every role and status, API tests for who gets 401, 403 or 404 and for nothing
leaking, small UI tests, then a manual check on phone and desktop with two accounts.

## Main risks ([details](plan.md#risks))

- A lot of new routes and rules; one access check and a role and status test matrix keep them consistent.
- Two people opening the same invite link at once; only one may win.
- The handover must never leave a campaign without a DM.
- Account deletion removes characters too, so the UI asks for a typed confirmation.
- Joining with a newly created character touches the existing creator a little.
