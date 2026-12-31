# Security policy

## Reporting a vulnerability

Please do not open a public issue for a security problem.
Use the "Report a vulnerability" button of the repository's Security tab (GitHub private vulnerability reporting).
If it is not available, contact the maintainer privately through the contact details of the GitHub profile.

## Secrets

- The Riot API key and every other secret live outside the repository: environment variables, .NET user secrets or the host's secret store.
- `appsettings.example.json` documents the settings; real values go in files that are ignored by Git (`appsettings.*.json`, `.env*`).
- Enable the local guard once per clone: `git config core.hooksPath .githooks`.
  The same checks run in continuous integration (`scripts/CheckSecrets.sh`).

### If a secret was committed or pushed

1. Revoke or regenerate it immediately (for the Riot API key, regenerate it in the Riot Developer Portal).
   Removing it from Git history does not make it safe again: assume it is compromised.
2. Remove it from the history (for example with `git filter-repo`) and force-push, then ask collaborators to re-clone.
3. Check the key's usage for abnormal activity.

## Supported versions

The project is in pre-alpha: only the `main` branch receives fixes.
