# 0001 - Architecture and scope

Date: 2026-12-31. Status: accepted (pre-alpha). Later decisions get their own numbered file.
Amended by 0002: the server no longer lives in this repository.

## Goal

Cross-platform desktop application (Windows, macOS, Linux), all in C#, to manage a League of Legends team.

## Platform and tooling

- .NET 10 (`net10.0`). .NET 8 and 9 reached end of support on 2026-11-10.
- UI: Avalonia. Video playback for the review feature will be prototyped with LibVLCSharp before it is confirmed.
- Licence: GPL-3.0-only (SPDX identifier `GPL-3.0-only`, chosen by the project owner) for the open-source parts.
  `apps/LolTeam.Server` is proprietary and is guarded by `scripts/CheckSecrets.sh`: nothing but `.gitkeep` may be committed there.
- Git: the repository is public from the start (decision of 2026-12-31). Everything committed is public for good,
  so secrets and proprietary code must never be committed; changes go through branches and pull requests.

## Projects

- `libs/ApiDataBridge`, `libs/ApiConnector`, `libs/AuthKit`: independent libraries, no cross references.
- `apps/LolTeam.Contracts` (shared DTOs) and `apps/LolTeam.Core` (pure rules) are separate projects.
- `apps/LolTeam.Stats` is separate from Core: statistics will become a large module.
- `apps/LolTeam.Client` and `apps/LolTeam.Server`: neither Client, Core nor Contracts may reference Server.
- Later phases: `Analysis.Ai`, `Review`, `Capture`.

## Riot API access

- Alpha (closed): a Riot personal API key held by the server only; players are identified by Riot ID (gameName#tagLine), resolved to a PUUID.
  The PUUID is what gets stored, because a Riot ID can change.
- Before any open beta: Riot Sign On (RSO), which requires an approved production key.
- A personal key must not serve a public application (open alpha and beta included).
- The server runs on the developer's machine during development, then moves to an always-on host before the beta.
- The server relays every Riot call (the key never ships in the client). Requests are queued to respect rate limits.

## Teams

- 10 slots: 5 players, 2 substitutes, 1 coach, 2 co-coaches. A person and a slot are modelled separately.
- Captain: a role, held by the team creator by default. The captain can hand it over.
- Replacement vote: possible when the captain has been inactive for 2 weeks. A majority of the active members is required, otherwise no replacement happens.
  A human-arbitrated administration request is available as a fallback.
- Vacation mode (captain): 3 weeks, renewable twice (9 weeks maximum), then at least 1 month before it can be used again.
  During that month, and after leaving vacation mode, the inactivity delay for the vote is reduced to 1 week.
- Activity is measured server-side (last connection).

## Data

- Collected queues: Flex, 5C5 (tournament queue, identifier to verify), Clash. SoloQ is optional and opt-in per player.
- A game counts only when all five team players are present; a substitute playing counts, with a display option (starter or substitute).
- Backlog of one year at team creation; main statistics kept 3 to 5 years (Riot keeps matches 2 years and timelines 1 year).
- Refresh at the start and end of each day, plus a manual refresh button.
- Raw games and timelines stay on the players' machines. Compact aggregates may be stored on the server.
  Storage volume per team will be measured once the setup runs; a short-lived server cache is an open option.

## Analysis and AI

- Statistics are computed by plain code. An AI agent only interprets results and produces visuals.
- The AI runs locally, so no third party receives Riot data.
- Projections display an uncertainty level (adjustable).
- Hardware prerequisites are tested after the agents are built.

## Draft, capture and review

- Draft: manual simulator first. Live draft only after Riot's ruling.
- Screen, input and voice capture are postponed to a later version (Windows and macOS only).
- Review: shared across clients (WebRTC with MQTT signalling) or used alone. Levels are implemented from level 0 upwards.

## Phasing

1. Team, collection, statistics without AI
2. AI analysis
3. Champion pool and cold draft
4. Review level 0
5. Capture
6. Live draft and AI review, after Riot's opinion

## Code standards

- English identifiers and comments; `//` comments only.
- PascalCase everywhere (fields, parameters and locals included). Names defined by the Riot API are mapped with
  `System.Text.Json` naming policies instead of leaking camelCase into C#.
- Prefixes: `Get` returns data, `Set` initialises or changes data, `Is` returns a boolean.
- No `var`; `for(;;)` is the only loop (`await foreach` allowed); explicit `using` lists; no implicit usings.
- Allman braces: every `{` and `}` on its own line.
- Binary operators written without spaces (`a=b`). Blank line after `{` and before `}`; single-statement `if` has no braces.
- Header comment per file, end-of-function comment after the closing brace.

## Open questions

- Where the proprietary server lives now that this repository is public (separate private repository suggested).
- Policy for outside contributions (the owner can only relicense code he or his contributors' agreement covers).
- Product name versus Riot trademark rules: kept as a working name until Riot's approval is sought.
