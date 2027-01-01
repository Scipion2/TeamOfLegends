# 0007 — Opponents and solo queue ranks

Status: proposed (validated in conversation by the owner on 2027-01-02, to be confirmed in review)

## Context

The owner wants the level of the opponents as a statistic. Riot's game details (match-v5) do not contain ranks: a rank comes from another service (league-v4, `GET /lol/league/v4/entries/by-puuid/{puuid}`), one call per player, and it describes the player at the moment of the call, not at the moment of the game.

## Decisions

- **What is kept for the five opponents of a team game**: the position, the champion played and the solo queue rank (tier, division, league points) with the moment it was read. No identifier or name of the opponent is stored in the new table (the raw game JSON, kept as before, still contains them).
- **Only recent games get a rank**: a rank is read only when the game is less than seven days old at collection time (`CollectionPolicy.GetIsOpponentRankWanted`). With collection twice a day, a rank is read a few hours after the game, so it describes the game. Older games keep the champions and have no rank. A game is never revisited later.
- **Unknown is not unranked**: `Unranked` means Riot answered that the player has no solo queue entry; a missing rank (null) means it was not read. Statistics built on ranks must leave both out of an average and show how many opponents were counted.
- **Failures**: a refusal that will not change (for example an unknown player) leaves that rank unknown and the game is stored. A temporary problem (too many requests, server error) is not caught by the collection: the run retries, and if it still fails the game is not stored and is tried again at the next run (for up to seven days). Storing the game without its rank would lose the rank for good.
- **Solo queue games have no opponents**: opponents are defined relative to a full team side, which only exists in Flex, 5v5 and Clash games.
- **Team members**: the rank of each player and substitute is read once (first collection after they have a place) and kept in `member_ranks` (latest rank only, with its date). It is read again only when the player asks for it (`MemberRankService.SetRankRefreshedAsync`). A failed refresh keeps the old rank.
- **Conversion of a rank to a number** (for an average level) is not decided here: it will be chosen with the owner when the statistic is built.
- **Server contract** (client-defined): `GET riot/ranks/solo?puuid=&platform=` answers `{ "tier": "gold", "division": 2, "leaguePoints": 55 }`. Tiers: unranked, iron, bronze, silver, gold, platinum, emerald, diamond, master, grandmaster, challenger. Division is 1 (best) to 4, and 0 for master and above or unranked. The server reads the `RANKED_SOLO_5x5` entry and answers `unranked` when there is none.
- **Request limits belong to the server**: it must count its own requests to Riot and slow down before the limit of its key, whatever the clients do (several clients share one key). The initial one-year collection does not read ranks for old games, so only the last week of games costs rank requests (five per game). To be done when the server is written.

## Consequences

- Database structure version 2: tables `match_opponents` (deleted with its game) and `member_ranks`.
- `IMatchRepository` gets a second `SetMatchStoredAsync` that also takes the opponents, and `GetOpponentsAsync`.
- **Open point**: a "refresh my rank" button for the player needs the client to know which team member is the signed-in user, and the current contract does not say (`TeamMemberDto` has no link with the account). The server must in any case check that the puuid belongs to the caller. Proposal: add the puuid of the current user to the team answer. Not done in this change.
