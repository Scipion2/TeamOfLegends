# Team of Legends

Cross-platform desktop application (Windows, macOS, Linux) to manage a League of Legends team from A to Z:
team and roles, automatic collection of team games, statistics and projections, champion pool and draft simulator,
game review.

> Status: pre-alpha, design phase. Working name.

## Repository layout

| Folder | Content |
|---|---|
| `libs/` | Independent, reusable libraries (`ApiDataBridge`, `ApiConnector`, `AuthKit`) |
| `apps/LolTeam.Contracts` | DTOs and routes shared by client and server |
| `apps/LolTeam.Core` | Pure business rules (teams, slots, captain, votes) |
| `apps/LolTeam.Stats` | Statistics computation |
| `apps/LolTeam.Client` | Avalonia desktop client |
| `apps/LolTeam.Analysis.Ai`, `Review`, `Capture` | Later phases |
| `tests/` | One folder per library and per project |
| `docs/` | Design notes and decision log |

## Development

- .NET 10 SDK.
- Enable the repository hooks once per clone: `git config core.hooksPath .githooks`.
- Build and test: `dotnet build TeamOfLegends.slnx` then `dotnet test --solution TeamOfLegends.slnx`.
- Coding standards are described in `docs/decisions` and checked by `scripts/CheckCodeStandards.sh` and the build; allowed references between projects are checked by `scripts/CheckProjectReferences.sh`.
- Never commit secrets: see `SECURITY.md`.

## License

Everything in this repository is released under the GNU General Public License v3.0 only (`GPL-3.0-only`, see `LICENSE`).
The server (Riot API key and login system) is kept outside this repository and is not open source.

## Disclaimer

Team of Legends isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or managing Riot Games properties. Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.
