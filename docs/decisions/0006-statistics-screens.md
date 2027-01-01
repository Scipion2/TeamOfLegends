# 0006 — Statistics screens, champion names and PDF export

Status: proposed (validated in conversation by the owner on 2027-01-01, to be confirmed in review)

## Decisions

- **Global statistics screen**: summary cards for the team (games, win rate with its 95 % Wilson interval, KDA, creep score per minute) followed by a table with one row per player. A click on a column header sorts the table; a second click reverses the order.
- **Shared filters** (global and detailed statistics): period (first and last day, both included: 00:00:00 to 23:59:59 local time), queues, positions, players, champion, substitutes (all, starters only, substitutes only) and remakes. "Everything checked" means "no restriction".
- **Champion names**: the name comes from `championName` in the raw game and is stored in each line (`PlayerGameLine.ChampionName`). `CollectionService.CurrentLinesVersion` is 2, so stored games are rebuilt from their raw JSON without downloading them again. The name is the internal Riot name (for example `MonkeyKing` for Wukong); a table of display names will be made later with the owner.
- **Charts** (detailed statistics, pull request E2a): drawn by hand with Avalonia, with no charting package (`apps/LolTeam.Client/Charts`). Horizontal bars per player, line over time (one point per week, Monday as first day, weeks without games give no point), bars per champion (the 10 most played, sorted by the chosen statistic), pie charts of the share of games per champion or per player (at most six slices, the rest grouped as "Others"). A pie always shows games, so the statistic list is hidden for it. The number of games is written next to each name in the bar charts, so that a value computed on one game is visible as such.
- **PDF export** (next pull request): PDFsharp (MIT licence, Core build, works on Windows, Linux and macOS). The page title, date, team name and active filters are real text; the tables and charts are captured from the screen as images. QuestPDF was not chosen: its licence is source-available, not OSI-approved, and its compatibility with GPL-3.0-only was not established.
- **Contact screen**: left empty for now (the owner will define a contact approach for all his projects).
- **Database screen**: read-only list of games, a click opens the details of one game (pull request E2b).
- **Opponents' data and ranks**: only the champion played and the SoloQ rank of the five opponents are kept, and only for games less than one week old at collection time; the rank of team members is read once, then updated only when the player asks for it. This is its own pull request (F), with its own record, placed before E2b.

## Consequences

`StatsFilter.ChampionIds` is replaced by `StatsFilter.ChampionNames`, and `StatsAggregator.GetAggregatesByChampion` is keyed by champion name.
