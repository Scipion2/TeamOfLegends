# 0006 — Statistics screens, champion names and PDF export

Status: proposed (validated in conversation by the owner on 2027-01-01, to be confirmed in review)

## Decisions

- **Global statistics screen**: summary cards for the team (games, win rate with its 95 % Wilson interval, KDA, creep score per minute) followed by a table with one row per player. A click on a column header sorts the table; a second click reverses the order.
- **Shared filters** (global and detailed statistics): period (first and last day, both included: 00:00:00 to 23:59:59 local time), queues, positions, players, champion, substitutes (all, starters only, substitutes only) and remakes. "Everything checked" means "no restriction".
- **Champion names**: the name comes from `championName` in the raw game and is stored in each line (`PlayerGameLine.ChampionName`). `CollectionService.CurrentLinesVersion` is 2, so stored games are rebuilt from their raw JSON without downloading them again. The name is the internal Riot name (for example `MonkeyKing` for Wukong); a table of display names will be made later with the owner.
- **Charts** (detailed statistics, pull request E2a): drawn by hand with Avalonia, with no charting package (`apps/LolTeam.Client/Charts`). Horizontal bars per player, line over time (one point per week, Monday as first day, weeks without games give no point), bars per champion (the 10 most played, sorted by the chosen statistic), pie charts of the share of games per champion or per player (at most six slices, the rest grouped as "Others"). A pie always shows games, so the statistic list is hidden for it. The number of games is written next to each name in the bar charts, so that a value computed on one game is visible as such.
- **PDF export** (pull request E2b): PDFsharp **pinned to 6.2.4**, the last release under the MIT licence. This entry first said "MIT licence" without checking the current version; that was wrong for recent versions. From 6.5.0 PDFsharp is AGPL-3.0 or a paid commercial licence (it throws `PdfSharpLicenseException` until the application declares one), so the version is pinned in `Directory.Packages.props` with a comment and must not be raised without a new decision. Consequences: 6.2.4 receives no more fixes (the vulnerable transitive package `System.Security.Cryptography.Pkcs` is pinned to 10.0.13 by hand, see advisory CVE-2026-84008); PDFsharp has no fonts of its own outside Windows, so Liberation Sans Regular and Bold (SIL Open Font License 1.1, GPL-compatible) are embedded in the client with their licence text (`apps/LolTeam.Client/Resources/Fonts/`) and served by `EmbeddedFontResolver`. The page title, date, team name and the filters last applied are real text; the results panel is captured as an opaque PNG (`ControlPngCapture`, 192 dpi, white background: a transparent PNG made the text edges too dark in the PDF) and cut over landscape A4 pages. A cut can fall through a table row or a chart. QuestPDF was not chosen: its licence is source-available, not OSI-approved, and its compatibility with GPL-3.0-only was not established.
- **Contact screen**: left empty for now (the owner will define a contact approach for all his projects).
- **Database screen**: read-only list of games, a click opens the details of one game (pull request E2b).
- **Opponents' data and ranks**: only the champion played and the SoloQ rank of the five opponents are kept, and only for games less than one week old at collection time; the rank of team members is read once, then updated only when the player asks for it. This is its own pull request (F), with its own record, placed before E2b.

## Consequences

`StatsFilter.ChampionIds` is replaced by `StatsFilter.ChampionNames`, and `StatsAggregator.GetAggregatesByChampion` is keyed by champion name.

## Database screen (pull request E2b-2)

- Read only. The list is built from the stored statistic lines (no second copy of the data): one row per game that has at least one line passing the shared filters, newest first (`StatsGames`). A game is kept when one of its lines passes, and its detail still shows the whole team, even the players the filter dropped. Remakes are hidden unless the filter counts them.
- The filters are folded by default on this screen, because the list needs the height.
- Clicking a row opens the detail in the same screen (button "Back to the list"). The detail shows our players (Riot ID, position, champion, kills / deaths / assists, "substitute" mark) and the opponents (position, champion, solo queue rank and the date it was read). Opponents are never named: only their champion and rank are stored (ADR 0007).
- A rank is shown as "Gold II - 45 LP"; Master and above have no division; "Unranked" means the player has no solo queue rank; "Unknown rank" means it was never read (old game or failed read).
- The raw JSON of the games is not read by this screen: everything shown is already in the lines and in the opponents table.
