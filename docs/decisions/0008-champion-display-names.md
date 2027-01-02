# 0008 — Champion display names

Status: proposed (validated in conversation by the owner on 2027-01-02, to be confirmed in review)

## Context

The games store the internal Riot name of each champion (`championName`, for example `MonkeyKing`). It is not always what a player reads in the game: `MonkeyKing` is Wukong, `MasterYi` is "Maître Yi" in French and "Master Yi" in English, `Nunu` is "Nunu et Willump" or "Nunu & Willump". The display name depends on the language, and Riot adds champions regularly.

## Decisions

- **The database keeps internal names** (filters, aggregation and storage do not change). Only what is shown is translated: the champion filter and its summary (so the PDF header too), the bars and pie slices per champion, the list of games and the detail of a game (our players and the opponents).
- **Exceptions only**: a table lists only the champions whose internal name differs from the display name. A champion that is not listed (or is too new) is shown with its internal name. On the data of 2027-01-02 (Data Dragon 16.24.1, French): 173 champions, 23 exceptions.
- **One embedded JSON file per language** (`apps/LolTeam.Client/Resources/ChampionNames/fr.json`, `en.json`) with the version of the game data it comes from. `IChampionNames.GetDisplayName` reads the language from the localizer, so nothing has to be refreshed by hand after a language change, except the filter list, which is sorted by display name again.
- **Sorting** is by display name with the accents split from the letters, so that "Zoé" is next to "Zoe" and before "Zyra".
- **The French table** was checked against the official French `champion.json` (Data Dragon 16.24.1). **The English table was written by hand, not checked** (`"Version": ""`): `K'Sante`, `Master Yi` and `Nunu & Willump` are the lines to verify against the English file.

## Next step (when the server exists)

- The server checks `https://ddragon.leagueoflegends.com/api/versions.json` **once a day** and compares the first version with the one it kept. Only when it changed does it download `champion.json` for each supported language and rebuild the exceptions. A fixed two-week rotation was rejected: Riot's calendar has Thursdays, gaps of three weeks and changes at short notice (see the official patch schedule).
- The clients ask the server (route such as `GET champions/names?language=fr`, answering the exceptions and the data version) and replace their embedded table only when the version received is newer. The clients never call Riot or Data Dragon themselves.
- `ChampionNames` will then read a downloaded table first and fall back to the embedded one. Nothing else has to change.
