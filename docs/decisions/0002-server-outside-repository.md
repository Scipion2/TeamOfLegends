# 0002 - Server kept outside the repository

Date: 2026-12-31. Status: accepted. Amends 0001.

## Context

The repository is public and GPL-3.0-only. The server holds the Riot API key handling and the login system and stays closed.

## Decision

- The server code is not committed to this repository. The folders `apps/LolTeam.Server` and `tests/LolTeam.Server` are removed
  and listed in `.gitignore`, so a server placed in the same working tree cannot be staged by accident.
- `scripts/CheckSecrets.sh` keeps refusing any file in those paths, as a second safety net.
- During development the server runs on the owner's machine; it is placed there directly and is not published through git.
- The server may reference `LolTeam.Contracts` (shared DTOs). Contracts therefore must never contain anything that should stay private.

## Consequences

- No history and no off-machine backup for the server unless the owner sets one up (a local git repository that is never pushed
  would give history; a private repository would give both).
- Moving the server to an always-on host before the beta will need a deployment step that does not go through this repository.
