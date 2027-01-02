# Team of Legends: detailed specification of phase 1

Status: **validated on 2027-01-01 and implemented** (merged into `main` on 2027-01-01, PR #10). Point 14 (the 5C5 queue identifier) is still open. Section 11 lists the differences between this specification and the code; where they differ, the code is right. This is the English copy of the French specification kept by the project owner.

Target: version 0.1, used to test the key features; comfort features (long-lived sign-in, etc.) come later.

Scope (validated): 3 libraries, Contracts, Core, Stats, a skeleton of the Avalonia client, tests. The server (outside the repository), Analysis.Ai, Review and Capture are excluded.

Decisions already taken: SQLite behind an interface, home-made MVVM base classes, a single solution `TeamOfLegends.slnx`, GPL-3.0-only, Allman braces.

---

## 0. Rules common to all files

- One public type per file; the file has the name of the type. Namespace = folder path (`LolTeam.Core.Rules`).
- Header: one short comment (purpose of the file). End of a function: a comment after the closing brace. Interfaces: one comment per member.
- Data = immutable `record`s (`init`). Nullable enabled. No `var`, no underscore, `for(;;)` only, Allman braces, blank lines after `{` and before `}`, operators glued (`a=b`).
- Asynchronous methods: `Async` suffix, last parameter `CancelToken` (not `ct`).
- Time goes through `TimeProvider` (standard .NET type), never `DateTime.Now`. Tests use a hand-written `ManualTimeProvider`.
- Test names in PascalCase without underscore: `GetKdaWhenDeathsAreZeroReturnsKillsPlusAssists`.
- Extra files: `TeamOfLegends.slnx`, `Directory.Packages.props` (central versions), one `.csproj` per project.

## 1. Reference graph

```
ApiDataBridge      (no reference)
ApiConnector       (no reference)
AuthKit            (no reference)     -> used by the server only
LolTeam.Contracts  (no reference)
LolTeam.Core       -> Contracts
LolTeam.Stats      -> Contracts, Core
LolTeam.Client     -> ApiDataBridge, ApiConnector, Contracts, Core, Stats
tests/<X>          -> <X> (+ xunit)
```

Safety rule: `scripts/CheckProjectReferences.sh` (in CI and in the commit hook) refuses any `ProjectReference` from a library to anything else, and any reference to the server.

NuGet packages: `Microsoft.IdentityModel.JsonWebTokens` (AuthKit); `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Microsoft.Data.Sqlite` (Client); `xunit.v3` and `Avalonia.Headless` (tests). Nothing else.

---

## 2. libs/ApiDataBridge: source-to-sink pipeline with resume

Principle: a source produces batches, a sink writes them, a checkpoint store remembers "where I am". The checkpoint **never** advances before the batch is written. A batch can therefore be read again after an incident: the sink must be idempotent.

| File | Role and members |
|---|---|
| `Abstractions/IDataSource.cs` | `IAsyncEnumerable<DataBatch<TItem>> GetBatchesAsync(string? ResumeToken, CancellationToken CancelToken)`: batches following the resume token (null = from the start) |
| `Abstractions/IDataSink.cs` | `Task SetBatchAsync(IReadOnlyList<TItem> Items, CancellationToken CancelToken)`: writes a batch, must be idempotent |
| `Abstractions/ICheckpointStore.cs` | `GetResumeTokenAsync(string PipelineName, ...)`, `SetResumeTokenAsync(...)`, `ClearResumeTokenAsync(...)` |
| `Model/DataBatch.cs` | `record DataBatch<TItem>(IReadOnlyList<TItem> Items, string? NextResumeToken)` |
| `Model/PipelineOptions.cs` | `Name`, `MaxRetries`=5, `InitialDelay`=1 s, `MaxDelay`=60 s, `BackoffFactor`=2, `JitterRatio`=0.2, `IsRetryable` (default: everything except cancellation and argument errors) |
| `Model/PipelineStatus.cs` | `enum`: `Completed`, `Cancelled`, `Failed` |
| `Model/PipelineProgress.cs` | `BatchesWritten`, `ItemsWritten`, `LastResumeToken` (for `IProgress<>`) |
| `Model/PipelineResult.cs` | `Status`, `BatchesWritten`, `ItemsWritten`, `LastResumeToken`, `Error` (nullable exception) |
| `Engine/RetryPolicy.cs` | `GetDelay(int AttemptNumber)`: capped exponential delay with jitter (random generator injected, so testable); `IsRetryable(Exception)` |
| `Engine/Pipeline.cs` | `RunAsync<TItem>(source, sink, checkpoints, options, progress?, CancelToken)`: loads the token, reads batches, writes each batch with retries, stores the token, reopens the source at the last token if reading fails midway, stops cleanly on cancellation. Throws no runtime exception: everything goes through `PipelineResult` |
| `Checkpoints/FileCheckpointStore.cs` | one JSON file per pipeline in a folder; atomic write (temporary file then replace); refuses names containing path separators |
| `Checkpoints/MemoryCheckpointStore.cs` | in-memory version (tests and temporary uses) |

Tests: resume after sink failure without advancing the token; resume after source failure; retries exhausted; cancellation; bounded jitter; atomic write; malicious pipeline name refused.

## 3. libs/ApiConnector: generic HTTP/JSON client

No knowledge of Riot. Everything specific (key, limits) is injected.

| File | Role and members |
|---|---|
| `Abstractions/IApiClient.cs` | `GetRawAsync(ApiRequest, ...)` returns `ApiRawResponse`; `SendAsync<TResponse>(ApiRequest, ...)` returns `ApiResponse<TResponse>` |
| `Abstractions/IApiAuthenticator.cs` | `SetAuthenticationAsync(HttpRequestMessage Request, CancellationToken)`: adds a header or token |
| `Abstractions/IRateLimiter.cs` | `WaitForSlotAsync(string Key, ...)`; `SetRetryAfter(string Key, TimeSpan Delay)` |
| `Model/ApiRequest.cs` | `Method`, `Path` (segments), `Query`, `Headers`, `Body` (object or null), `RateLimitKey` |
| `Model/ApiResponse.cs` | `ApiResponse<T>`: `StatusCode`, `Value`, `Headers`; `ApiRawResponse`: `StatusCode`, `Headers`, `Body` (text) |
| `Model/ApiClientOptions.cs` | `BaseAddress`, `Timeout`=30 s, `MaxRetries`=3, `RetryStatusCodes` (429, 500, 502, 503, 504), `UserAgent`, `JsonOptions` |
| `Auth/NoAuthenticator.cs` | does nothing |
| `Auth/HeaderApiKeyAuthenticator.cs` | fixed header (name, value); the value never appears in an error message |
| `Auth/BearerTokenAuthenticator.cs` | receives an asynchronous function that supplies the token (for the server's JWT) |
| `RateLimit/RateLimitRule.cs` | `MaxRequests`, `Window` |
| `RateLimit/SlidingWindowRateLimiter.cs` | several rules per key (e.g. 20 per second and 100 per 2 minutes), sliding window, injected `TimeProvider`, honours `Retry-After` |
| `RateLimit/NoRateLimiter.cs` | limits nothing |
| `Errors/ApiException.cs` | `StatusCode`, `RawBody` (cut at 2,000 characters), `RetryAfter`, `IsTransient` |
| `Http/UrlBuilder.cs` | `GetUrl(Segments, Query)`: escapes each segment (a Riot ID can contain spaces and accents) |
| `Http/ApiClient.cs` | waits for a slot, authenticates, sends, reads `Retry-After` on 429, retries on transient codes with exponential delay, deserializes through `JsonOptions`, throws `ApiException` on other errors |

Tests: segment escaping, 429 with `Retry-After`, retries then success, final failure, two-rule sliding window (simulated time), key absent from error messages. The network is simulated by a test `HttpMessageHandler`.

Riot limits for reference: a personal key gives 20 requests per second and 100 per 2 minutes, counted per region.

## 4. libs/AuthKit: home-made sign-in (used by the server)

| File | Role and members |
|---|---|
| `Abstractions/IPasswordHasher.cs` | `GetHash(string Password)`, `IsPasswordValid(string Password, string StoredHash)`, `IsRehashNeeded(string StoredHash)` |
| `Abstractions/ITokenService.cs` | `GetAccessToken(string UserId)`, `GetValidationAsync(string AccessToken)` (asynchronous: the synchronous call of the token library is obsolete) |
| `Abstractions/IUserCredentialStore.cs` | `GetByLoginAsync`, `SetNewUserAsync` (fails if the login exists), `SetPasswordHashAsync` |
| `Abstractions/ISessionStore.cs` | `SetSessionAsync`, `GetByRefreshHashAsync`, `SetRevokedAsync(sessionId)`, `SetAllRevokedAsync(userId)` |
| `Abstractions/ILoginThrottle.cs` | `IsLocked(string Key)`, `SetFailure(string Key)`, `SetSuccess(string Key)` |
| `Passwords/Pbkdf2PasswordHasher.cs` | PBKDF2-HMAC-SHA256, 600,000 iterations, 16-byte salt, format `pbkdf2-sha256$iterations$salt$hash`; constant-time comparison (`CryptographicOperations.FixedTimeEquals`) |
| `Passwords/PasswordPolicy.cs` | length 12 to 128; at least one upper-case letter, one lower-case letter and one digit |
| `Tokens/JwtOptions.cs` | `Issuer`, `Audience`, `SigningKey` (at least 32 bytes, read by the application from an environment variable), `AccessLifetime`=15 min |
| `Tokens/JwtTokenService.cs` | HS256 only (the algorithm is imposed at validation), claims `sub`, `jti`, `iat`, `exp`, `iss`, `aud`, clock tolerance 30 s |
| `Tokens/TokenValidation.cs` | `IsValid`, `UserId`, `Error` |
| `Tokens/RefreshTokenGenerator.cs` | 32 random bytes (base64url); only the SHA-256 hash is stored |
| `Sessions/Session.cs` | `Id`, `UserId`, `RefreshHash`, `CreatedAt`, `ExpiresAt`, `IsRevoked` |
| `Service/AuthService.cs` | `RegisterAsync`, `LoginAsync`, `RefreshAsync` (token rotation; reuse of an old token revokes all the user's sessions), `LogoutAsync`, `GetAccessValidationAsync` |
| `Service/AuthResult.cs` | `IsSuccess`, `AccessToken`, `RefreshToken`, `Error` |
| `Model/UserCredential.cs`, `Passwords/PasswordViolation.cs`, `Service/AuthServiceOptions.cs` | added while writing: stored user, list of unmet password rules, lifetime of the refresh token (30 days) |
| `Service/AuthError.cs` | `enum`: `InvalidCredentials`, `AccountLocked`, `WeakPassword`, `LoginAlreadyUsed`, `InvalidLogin` (added), `InvalidRefreshToken` |
| `Throttle/MemoryLoginThrottle.cs` | 5 failures in 15 minutes lock the key for 15 minutes |
| `Memory/MemoryUserCredentialStore.cs`, `MemorySessionStore.cs` | for tests; the server will provide its persistent versions |

Security choices: an unknown user and a wrong password give the same error and take a comparable time (a dummy hash is computed). The PBKDF2 figures follow OWASP (600,000 iterations with HMAC-SHA256). OWASP lists Argon2id as the first choice, but it is not in the .NET standard library: adding it would require an external package. PBKDF2 is recommended for phase 1.

Tests: hashing and verification, old format to rehash, expired JWT, modified signature, token with the `none` algorithm, rotation and reuse detection, lock-out, duplicate registration.

---

## 5. apps/LolTeam.Contracts: exchanged objects (public)

Nothing secret may appear here: the server uses these too.

**Enums** (`Enums/`): `SlotKind` (`Player`, `Substitute`, `Coach`, `CoCoach`); `QueueKind` (`SoloQueue`, `Flex`, `Tournament`, `Clash`, `Other`); `TeamSide` (`Blue`=100, `Red`=200); `GamePosition` (`Top`, `Jungle`, `Middle`, `Bottom`, `Utility`, `Unknown`); `PlatformRoute` (`Br1`, `Eun1`, `Euw1`, `Jp1`, `Kr`, `La1`, `La2`, `Na1`, `Oc1`, `Tr1`, `Ru`, `Ph2`, `Sg2`, `Th2`, `Tw2`, `Vn2`, `Me1`; list to be rechecked with Riot); `RegionalRoute` (`Americas`, `Asia`, `Europe`, `Sea`); `ApiErrorCode`.

**Routes**: `Routes/ApiRoutes.cs`, path constants: `auth/register`, `auth/login`, `auth/refresh`, `auth/logout`; `riot/account/by-riot-id`; `riot/matches/ids`; `riot/matches/{matchId}`; `teams`, `teams/{id}`, `teams/{id}/slots`, `teams/{id}/captain`, `teams/{id}/vacation`, `teams/{id}/votes`. The server relays Riot's JSON unmodified (it does not store games).

**Auth** (`Auth/`): `RegisterRequest`, `LoginRequest`, `RefreshRequest`, `LogoutRequest`, `AuthTokensResponse`.

**Riot, useful subset** (`Riot/`):
- `ResolveRiotIdResponse`: `Puuid`, `GameName`, `TagLine`.
- `MatchDto` → `MatchMetadataDto` (`MatchId`, `Participants` = list of PUUIDs) and `MatchInfoDto` (`GameCreation`, `GameDuration` in seconds, `GameEndTimestamp`, `GameMode`, `GameType`, `GameVersion`, `QueueId`, `MapId`, `PlatformId`, `Participants`, `Teams`).
- `ParticipantDto`: `Puuid`, `RiotIdGameName`, `RiotIdTagline`, `ChampionId`, `ChampionName`, `TeamId`, `TeamPosition`, `Win`, `GameEndedInEarlySurrender`, `Kills`, `Deaths`, `Assists`, `ChampLevel`, `GoldEarned`, `TotalMinionsKilled`, `NeutralMinionsKilled`, `TotalDamageDealtToChampions`, `TotalDamageTaken`, `DamageDealtToObjectives`, `DamageDealtToTurrets`, `VisionScore`, `WardsPlaced`, `WardsKilled`, `VisionWardsBoughtInGame`, `TimeCCingOthers`, `Summoner1Id`, `Summoner2Id`, `Item0` to `Item6`, `FirstBloodKill`, `TimePlayed`.
- `MatchTeamDto` (`TeamId`, `Win`, `Bans`), `BanDto`.
- `RiotJson.cs`: `System.Text.Json` options with `JsonNamingPolicy.CamelCase` (properties stay PascalCase in code); `GetMatch(string Json)`.
The raw JSON is kept as is on the client; fields that are not listed remain available in it.

**Teams** (`Teams/`): `TeamDto`, `TeamMemberDto`, `SlotDto` (`Kind`, `Index`), `VacationStateDto`, `CaptainVoteDto`, `BallotDto`; requests: `CreateTeamRequest`, `SetSlotRequest`, `ClearSlotRequest`, `TransferCaptainRequest`, `StartVacationRequest`, `EndVacationRequest`, `OpenVoteRequest`, `CastBallotRequest`, `SetSoloQueueOptInRequest`; `ApiErrorResponse` (`Code`, `Message`).

Tests: deserialization of a sample game (test JSON file), unknown fields ignored, Riot field names recognized.

## 6. apps/LolTeam.Core: pure business rules

The team state is managed by the server (it measures the last sign-in itself). Server and client share these rules.

**Model** (`Model/`): `Team` (`Id`, `Name`, `CreatedAt`, `CaptainPuuid`, `Members`, `Vacation`, `OpenVote`); `TeamMember` (`Puuid`, `GameName`, `TagLine`, `Slot`, `JoinedAt`, `LastActiveAt`, `IsSoloQueueOptIn`); `TeamSlot` (`Kind`, `Index`); `VacationState` (`IsActive`, `CycleStartedAt`, `PeriodEndsAt`, `RenewalCount`, `LastEndedAt`); `CaptainVote` (`CandidatePuuid`, `OpenedBy`, `OpenedAt`, `ClosesAt`, `ElectorateSnapshot`, `Ballots`); `Ballot`; `VoteOutcome` (`Pending`, `Elected`, `Rejected`, `Expired`, `Cancelled`).

**Parameters**: `Rules/TeamRulesOptions.cs` (defaults): `CaptainInactivityDelay`=14 d, `ReducedInactivityDelay`=7 d, `ActiveMemberWindow`=14 d, `VacationPeriod`=21 d, `VacationMaxRenewals`=2, `VacationCooldown`=30 d, `VoteDuration`=7 d, `SlotCapacities` (5, 2, 1, 2).

**Result**: `Rules/RuleResult.cs`: `RuleResult<T>` (`IsSuccess`, `Value`, `Error`); `RuleError` (enumeration: `SlotFull`, `SlotOccupied`, `MemberUnknown`, `NotCaptain`, `VacationActive`, `VacationCooldown`, `VacationLimitReached`, `VoteNotAllowed`, `VoteAlreadyOpen`, `BallotNotAllowed`, ...).

**Rules** (`Rules/`, stateless classes, time supplied by `TimeProvider`):
- `SlotRules`: `GetSlotCapacity(SlotKind)`, `GetFreeSlots(Team, SlotKind)`, `SetMemberInSlot(Team, Member, TeamSlot)`, `SetSlotCleared(Team, TeamSlot)`. One PUUID can occupy only one slot.
- `ActivityRules`: `IsMemberActive(TeamMember, DateTimeOffset Now)`, `GetActiveMembers(Team, Now)`.
- `CaptainRules`: `SetCaptainTransfer(Team, FromPuuid, ToPuuid)`, `GetInactivityDelay(Team, Now)` (7 d while the reduced delay runs, otherwise 14 d), `IsCaptainVoteAllowed(Team, Now)` (captain inactive for at least the delay and vacation mode off).
- `VacationRules`: `SetVacationStarted`, `SetVacationRenewed`, `SetVacationEnded`. 3 weeks, 2 renewals (9 weeks at most from the start of the cycle), then at least 1 month before starting again.
- `VoteRules`: `SetVoteOpened`, `SetBallotCast`, `GetVoteOutcome(Team, Now)`. One candidate per vote. Electorate = members active when the vote opens (frozen list), captain excluded. Elected if more than half of this electorate votes yes before `ClosesAt`; otherwise nobody is replaced. If the captain becomes active again, the vote is cancelled.

**Team games** (`Games/`):
- `QueueCatalog.cs` + `QueueDefinition.cs`: queue identifier to `QueueKind`, data-driven (see point 14).
- `GameEligibilityRules.cs`: `GetParticipation(MatchDto, Team)` returns the game if exactly 5 participants on the same side are players or substitutes of the team (`TeamParticipation`: `Side`, `StarterPuuids`, `SubstitutePuuids`), otherwise nothing; `IsRemake(MatchDto)` (game shorter than 5 minutes, or ended by early surrender).
- `CollectionPolicy.cs`: `GetBacklogStart(DateTimeOffset TeamCreatedAt)` (one year before), `GetRetentionStart(DateTimeOffset Now, int Years)`.
- `Riot/RegionRouting.cs`: `GetRegionalRoute(PlatformRoute)`.

**Conversions**: `Mapping/TeamMapper.cs`: `GetTeam(TeamDto)`, `GetTeamDto(Team)`.

Tests: every rule, including date edge cases (exactly 14 days, 21 days, 63 days, 30 days), exact majority (tie = rejection), captain returning during a vote, game with 4 members (refused), game with a substitute (accepted and flagged), game on the opposing side only, remake.

## 7. apps/LolTeam.Stats: statistics computation

| File | Role and members |
|---|---|
| `Model/PlayerGameLine.cs` | one line per player and per game: `MatchId`, `GameStart`, `QueueKind`, `Puuid`, `Position`, `ChampionId`, `Win`, `Side`, `IsSubstitute`, `DurationSeconds`, `Kills`, `Deaths`, `Assists`, `CreepScore`, `Gold`, `DamageToChampions`, `VisionScore`, team totals (`TeamKills`, `TeamGold`, `TeamDamage`) |
| `Model/GameLineBuilder.cs` | `GetLines(MatchDto, TeamParticipation, int LinesVersion)`: lines for the 5 team players |
| `Metrics/GameMetrics.cs` | `GetKda`, `GetCreepScorePerMinute`, `GetGoldPerMinute`, `GetDamagePerMinute`, `GetKillParticipation`, `GetDamageShare`, `GetGoldShare`, `GetVisionScorePerMinute`. Division by zero: KDA = kills+assists if no death; shares = 0 if the total is zero |
| `Filters/SubstituteDisplay.cs` | `enum`: `All`, `StartersOnly`, `SubstitutesOnly` |
| `Filters/StatsFilter.cs` | `From`, `To`, `QueueKinds`, `Puuids`, `Positions`, `ChampionIds`, `SubstituteDisplay`, `IncludeRemakes`=false |
| `Aggregation/AggregateStats.cs` | `Games`, `Wins`, `Losses`, `WinRate`, averages (KDA, CS/min, damage/min, vision/min, kill participation, shares), totals |
| `Aggregation/StatsAggregator.cs` | `GetAggregate(lines, filter)`, `GetAggregatesByPlayer`, `GetAggregatesByChampion`, `GetAggregatesByPosition`, `GetAggregatesByQueue` |
| `Aggregation/WinRateInterval.cs` | `GetWilsonInterval(Wins, Games, Confidence)`: confidence interval of the win rate (useful because a team has few games). Optional |
| `Catalog/StatDefinition.cs`, `StatCatalog.cs` | predefined list of fine-grained statistics: identifier, category, label key, read function on `AggregateStats` |

Tests: every formula with hand-computed values, combined filters, substitutes, no game, single-line games.

---

## 8. apps/LolTeam.Client: Avalonia client (working skeleton)

**Start-up**: `LolTeam.Client.csproj` (desktop application, compiled bindings on), `Program.cs`, `App.axaml` and `App.axaml.cs` (theme, view models), `AppServices.cs` (hand-made assembly of services, no injection container), `AppInfo.cs` (name and version).

**Theme** (`Theme/`): `Palette.axaml` (colours: navy, gold, logo cyan, sober greys), `Controls.axaml` (styles of buttons, fields, lists). `Assets/`: icon (PNG, ICO) of the chosen logo.

**Screens**:
- `Views/MainWindow`: persistent header (`HeaderView`: name and version, dot if a new version exists, Refresh, Settings and Menu buttons), content area, side menu (`MenuView`).
- `Views/SettingsView` + `TeamSettingsView`: entry of the members (one Riot ID per slot), queue(s) to collect, choice of the database location.
- `Views/PlaceholderView`: Database browsing, Global statistics, Detailed statistics and Contact screens (show "coming soon").

**ViewModels**: `ViewModelBase` (change notification), `RelayCommand`, `AsyncRelayCommand` (handles cancellation and the "running" state), `ScreenId` (enum), `MainWindowViewModel`, `HeaderViewModel`, `MenuViewModel`, `SettingsViewModel`, `TeamSlotViewModel`, `PlaceholderViewModel`.

**Services** (`Services/`):
- `INavigationService` / `NavigationService`.
- `AppSettings` (database location, language, collected queue(s), region); `ISettingsStore` / `JsonSettingsStore` (file in the user's data folder, atomic write).
- `IServerClient` / `ServerClient`: sign-in, token, Riot ID resolution, game list, game download, reading and changing the team, through `ApiConnector` and `Contracts`. Tokens stay **in memory** (see point 11).
- `Collection/TeamMatchSource` (an `ApiDataBridge` source: for each member, paged list of identifiers in the collection window, merge without duplicates, download of missing games), `Collection/SqliteMatchSink` (idempotent sink), `Collection/CollectionService` (runs the pipeline, exposes progress), `Collection/CollectionScheduler` (start and end of day, plus the Refresh button; catches up a missed run).
- `IUpdateChecker` / `UpdateChecker`: compares the version with the latest version published on GitHub (for the dot).

**Local data** (`LocalData/`): `SqliteDatabase` (opening, options, migrations through `PRAGMA user_version`), `Migrations/Migration001.cs` (tables `matches`: identifier, region, date, queue, duration, raw JSON; `game_lines`: statistics lines with `LinesVersion`; `checkpoints`), `IMatchRepository` / `SqliteMatchRepository`. When `LinesVersion` changes, lines are recomputed from the raw JSON.

Tests (`tests/LolTeam.Client`): ViewModels, migrations on a temporary SQLite database, write idempotence, scheduler with simulated time, `ServerClient` against a fake HTTP server, real windows loaded without a screen. The real rendering cannot be checked by the author of the code.

---

## 9. Split into pull requests

1. **PR A**: solution, packages, reference-check script, the 3 libraries and their tests.
2. **PR B**: Contracts and Core and their tests.
3. **PR C**: Stats and its tests.
4. **PR D**: Client and its tests, split in two: **D1** (Avalonia shell, theme, texts, settings, local SQLite database) and **D2** (server client, collection, scheduler, Team screen, update check).

Each PR compiles and passes its tests before the push.

## 10. Points to validate (default proposal in brackets)

1. Time through `TimeProvider` rather than a home-made interface (yes).
2. Verbs other than `Get`/`Set`/`Is` allowed when none of the three fits (`Run`, `Start`, `Open`, `Cast`, named precisely) (yes).
3. One public type per file (yes).
4. Hand assembly of services, no injection container (yes).
5. **Validated with change**: default interface language = French, English as an option, other languages later (resource files).
6. Team state authoritative on the server, shared rules (yes).
7. Vote parameters: one candidate per vote, 7 days, electorate frozen at opening, more than half of the active members (yes).
8. "Active member" = signed in at least once in the last 14 days (yes).
9. Reduced one-week delay: it runs from the end of vacation mode to 30 days later, i.e. during the whole waiting delay before reactivation (yes). During vacation mode itself, no vote is possible.
10. Ignored games: remakes (under 5 minutes or early surrender) (yes).
11. Phase 1: sign-in tokens in memory only, so sign in again at each launch. "Remember me" needs an operating-system vault (Windows, macOS and Linux each have their own) and comes later (yes).
12. Hashing: PBKDF2-SHA256 with 600,000 iterations rather than Argon2id (yes).
13. **Validated with change**: password of 12 to 128 characters, with at least one upper-case letter, one lower-case letter and one digit.
14. **Received on 2027-01-01**: the supplied `queues.json` confirms 420 (Solo), 440 (Flex) and 700 (Clash), but contains no "Ranked 5s" / tournament queue (its last entries are 2300 and 2400). The 5C5 identifier must be read from a real game (`info.queueId`). Until then, 5C5 is an empty configuration entry in `queues.json`.
15. `scripts/CheckProjectReferences.sh` (yes).
16. Wilson interval on win rates (yes, optional).
17. Update dot: reading published versions on GitHub (yes).

## 11. Differences found during implementation

What differs from the text above (the code is right):

**Organization**
- The PRs were stacked (A, B, C, D1, D2). PRs B to D2 were merged into their base branches, then sent to `main` by PR #10. For later work: PRs straight from `main`.
- The checks (`CheckCodeStandards`, `CheckSecrets`, `CheckProjectReferences`) run in CI and in the commit hook. A line containing `allow-standard` is exempt from the standards check (`foreach` forced by non-generic Avalonia and `ResourceSet` APIs). A line containing `allow-secret` is exempt from the secrets check (dummy passwords in tests).
- The test runner is Microsoft Testing Platform (`global.json`), not VSTest: `dotnet test --solution TeamOfLegends.slnx`.
- Analyzers are errors. Deliberate suppressions: CA1822 (Core, Stats, Client), CA1861 (tests), CA1725 (Client: our PascalCase rule on parameters wins over the lower-case names of `ICommand`).

**PR B (Contracts, Core)**
- `Rules/RuleResult.cs` is completed by `RuleResults`, and a `VoteResolution` type is added for the result of a vote.
- `StartVacationRequest` carries `IsRenewal` (a renewal goes through the same request).
- `queues.json` lives in `apps/LolTeam.Core/Games/`. It does not contain 5C5 (point 14). `QueueCatalog.GetQueueIds(QueueKind)` is added (identifiers of a queue kind, ascending).

**PR C (Stats)**
- Both date bounds of the filter are **inclusive** (`From` and `To`). The interface must send 00:00:00 for the start and 23:59:59 for the end.
- `StatFormat`: `Count`, `Fractional`, `Percentage`.

**PR D (Client)**
- The settings store is synchronous (atomic write). The repository reads lines with `GetLinesAsync(FirstDate, LastDate)`.
- Team screen separate from Settings (`TeamSettingsView`) with the server sign-in built in: server address, login, password (never saved), team creation, 10 slots (5 players, 2 substitutes, 1 coach, 2 co-coaches).
- Server contract defined by the client: see `docs/decisions/0005-client-server-contract-and-collection.md`.
- Collection: 06:00 and 23:00 local time while the user is signed in, catch-up at start-up, retry 30 minutes after a failure, never two collections at once. Window: one year before the team creation on the first run, then one day before the last success (stored in the `checkpoints` table, key `collection.lastSuccess`).
- Solo queue is optional per player: only players who opted in produce solo-queue lines, and a solo-queue game does not require the five team players.
- A game that gives no team line is still stored with its raw JSON, so it is not downloaded again. A game with unreadable JSON is skipped and reported; the collection then does not count as successful.
- `CollectionService.CurrentLinesVersion`=1 at that time (now 2, see below): games stored with an older version are rebuilt from their raw JSON.
- Application version: 0.1.0 (`<Version>` of the client project).

**Screens added after the skeleton (PRs E1, E2a, F, E2b; details in ADR 0006 and 0007)**
- The Database, Global statistics and Detailed statistics entries are no longer placeholders. **Contact stays an empty placeholder** on purpose: the owner will define one contact approach for all his projects (to be reminded once the first draft works without bugs).
- **Champion name**: `PlayerGameLine.ChampionName` (internal Riot name, for example `MonkeyKing`) is stored in each line; `StatsFilter.ChampionIds` becomes `ChampionNames`, and `GetAggregatesByChampion` is keyed by name. `CollectionService.CurrentLinesVersion` is now **2** (stored games are rebuilt from their raw JSON). Display names come from one embedded table per language, with the internal name as fallback (ADR 0008); the server will refresh the tables once a patch changes the version (later).
- **Shared filters** (`StatsFilterViewModel`): period (first and last day included), queues, positions, players, champion, substitutes, remakes. "Everything checked" means "no restriction".
- **Global statistics**: summary cards (games, win rate with its Wilson interval, KDA, creep score per minute) and a sortable table per player.
- **Detailed statistics**: statistic chosen from a list; charts drawn by hand with Avalonia (`Charts/`, no charting package): bars per player, line per week, bars per champion (10 most played), pie of games per champion or player (six slices at most, the rest is "Others").
- **PDF export** (both statistics screens): **SkiaSharp** (MIT, already brought by Avalonia), not PDFsharp (AGPL or commercial since 6.5). Liberation Sans is embedded. Header as real text, results panel captured as an opaque PNG and cut over landscape A4 pages.
- **Opponents and ranks** (PR F, ADR 0007): database version 2 adds `match_opponents` and `member_ranks`. Only champion, position and solo queue rank of the five opponents are kept, and a rank is read only for games less than one week old at collection time. Open points: the signed-in user's puuid in the team answer (for a "refresh my rank" button), and the conversion of a rank to a number.
- **Database screen** (PR E2b): read-only list of games built from the stored lines (`StatsGames`, newest first), a click opens the detail (our players and the opponents with their rank) inside the same screen.

**AuthKit**: `GetValidationAsync` replaces the synchronous call, `InvalidLogin` is added to `AuthError` (see the table in section 4).

## Sources

- Riot, limits and keys: https://developer.riotgames.com/docs/portal
- Riot, queues and `queues.json`: https://developer.riotgames.com/docs/lol
- match-v5, parameters (`startTime`, `endTime`, `queue`, `start`, `count` maximum 100): https://apis.io/apis/riot-games/riot-games-match-api/
- Regional routing: https://www.skills.lc/shepherdjerred/scout-for-lol/shepherdjerred-scout-for-lol-claude-skills-riot-api-reference-skill-md
- Ranked 5s (experiment 2, 11 September 2026 to 7 January 2027): https://support.riotgames.com/ja-jp/league-of-legends/events/ranked-5s
- OWASP, password storage: https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html
