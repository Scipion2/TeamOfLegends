# 0005 — Client/server contract and game collection

Status: proposed (awaiting the owner's confirmation)

## Context

The server is proprietary and lives outside this repository (see 0002). The client is written first, so the contract below is defined by the client and the server must follow it.

## Server contract (as called by the client)

| Call | Route | Notes |
| --- | --- | --- |
| Sign in / register | `POST auth/login`, `POST auth/register` | Tokens are kept in memory only. |
| Renew / sign out | `POST auth/refresh`, `POST auth/logout` | The client refreshes once after a 401, then gives up. |
| Riot account | `GET riot/account/by-riot-id?gameName&tagLine&platform` | |
| Game identifiers | `GET riot/matches/ids?puuid&platform&startTime&endTime&start&count[&queue]` | Times in seconds; answer is a JSON array of strings. |
| One game | `GET riot/matches/{matchId}` | Raw Riot JSON. |
| Solo queue rank | `GET riot/ranks/solo?puuid&platform` | `{ tier, division, leaguePoints }` (see record 0007). |
| Team | `GET teams` | Array of the user's teams; the client takes the first. |
| Create team | `POST teams` | `CreateTeamRequest`. |
| Place a member | `PUT teams/{id}/slots` | `SetSlotRequest`. |
| Empty a place | `DELETE teams/{id}/slots` | `ClearSlotRequest` in the body. |

Team calls answer with the whole `TeamDto`. Enumerations are written in camelCase (for example `"coCoach"`).

## Collection rules

- Queues asked for: those selected in the settings. Solo queue is asked only for players who opted in.
- Identifiers are listed per member and queue, in pages of 100, merged without duplicates; already stored games are not downloaded again.
- Games are downloaded in batches of 10. A game that gives no line for the team (for example a stranger in the group) is still stored with its raw JSON so it is not downloaded again.
- A game whose JSON cannot be read is skipped and reported; the run then does not count as a success.
- Window: from one year before the team creation on the first run, then from one day before the last success. Both dates are inclusive (see the date filter decision).
- Last success is kept in the local database (`checkpoints`, key `collection.lastSuccess`).
- Automatic runs at 06:00 and 23:00 local time while signed in; a missed run is made up at start-up; after a failure the run is tried again 30 minutes later. A manual button starts a run at any time, and two runs never overlap.
- Stored lines carry a format version. When the format changes, stored games are rebuilt from their raw JSON without downloading them again.

## Update check

At start-up the client reads `tag_name` of the latest GitHub release of the repository and shows a dot when it is newer than the running version. Any error means "no update".
