# 0003 - Phase 1 technical choices

Date: 2027-01-01. Status: accepted. Complements 0001.

## Context

Phase 1 delivers version 0.1: the three reusable libraries, the contracts, the team rules, the statistics and a first client.
Version 0.1 exists to test the key features; comfort features (long-term login, more languages) come later.

## Decisions

- **One solution**: `TeamOfLegends.slnx` holds every project; packages are versioned centrally in `Directory.Packages.props`.
- **Tests**: xunit v3 on the Microsoft Testing Platform. With the .NET 10 SDK the runner must be selected in `global.json`,
  and the command is `dotnet test --solution TeamOfLegends.slnx`.
- **Local storage**: SQLite behind an interface (`IMatchRepository`), so the storage can change without touching the rest.
- **MVVM**: a small hand-written base (`ViewModelBase`, `RelayCommand`, `AsyncRelayCommand`), no MVVM framework.
- **Time**: the standard `TimeProvider` is injected wherever time matters, so tests control the clock.
- **Passwords**: PBKDF2-HMAC-SHA256 with 600,000 iterations (OWASP minimum for this algorithm); Argon2id is preferred by OWASP
  but is not part of the .NET base library, and adding it would mean an external package. Passwords need 12 to 128 characters
  with at least one uppercase letter, one lowercase letter and one digit. An older hash is upgraded at the next successful login.
- **Access tokens**: HS256 JWT valid 15 minutes; the algorithm is enforced when validating, so `alg: none` and other algorithms are refused.
  Validation is asynchronous (`GetValidationAsync`) because the synchronous call of the token library is deprecated.
- **Refresh tokens**: opaque, rotated at each use, only their SHA-256 hash is stored; presenting an already used token closes every session of the user.
- **Login throttle**: 5 failures within 15 minutes lock the login for 15 minutes. Unknown logins are counted too, so the lock does not reveal which accounts exist.
- **Tokens on the client**: kept in memory only in 0.1 (no long-term login yet).
- **Interface language**: French by default, English as an option, other languages later, through resource files.
- **Queue identifiers**: never hard-coded. An editable data file maps a Riot queue id to a kind (solo, flex, tournament, clash, other),
  because Riot adds, renames and removes queues (the "Ranked 5s" experiment runs until 2027-01-07 and may disappear).
- **Rate limits**: the limiter supports several rules per key (Riot personal keys allow 20 requests per second and 100 per 2 minutes, per region).
