#!/usr/bin/env bash
# Scans files for secrets that must never be committed (Riot API keys, private keys, hard-coded credentials).
# Usage: scripts/CheckSecrets.sh [file ...]   (default: every tracked file)
# A line ending with "allow-secret" is exempt (use only for documented dummy values).

set -u

Violations=0

if [ "$#" -gt 0 ]; then
    FileList=$(printf '%s\n' "$@")
else
    FileList=$(git ls-files)
fi

# Riot API key format: RGAPI-xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx (hexadecimal groups).
RiotKeyPattern='RGAPI-[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}'
PrivateKeyPattern='-----BEGIN [A-Z ]*PRIVATE KEY-----'
CredentialPattern='(password|passwd|secret|api[_-]?key|token)["'"'"']?[[:space:]]*[:=][[:space:]]*["'"'"'][^"'"'"'[:space:]]{8,}["'"'"']'

while IFS= read -r File; do

    [ -f "$File" ] || continue

    # The server is proprietary and this repository is public: only .gitkeep may live in its folders.
    case "$File" in
        apps/LolTeam.Server/*|tests/LolTeam.Server/*)
            if [ "$(basename "$File")" != ".gitkeep" ]; then
                echo "$File: the server is proprietary and must not be committed to this public repository"
                Violations=$((Violations+1))
                continue
            fi
            ;;
    esac

    # Forbidden file names: these hold secrets by nature.
    case "$(basename "$File")" in
        appsettings.example.json) ;;
        .env|.env.*|*.env|secrets.json|*.pfx|*.p12|*.pem|*.key|*.jks|*.keystore|id_rsa*|id_ed25519*)
            echo "$File: forbidden file name (secret material)"
            Violations=$((Violations+1))
            continue
            ;;
        appsettings.*.json)
            echo "$File: environment-specific appsettings must not be committed"
            Violations=$((Violations+1))
            continue
            ;;
    esac

    # The scanner holds the patterns themselves; skip it.
    case "$File" in
        scripts/CheckSecrets.sh|*/scripts/CheckSecrets.sh) continue ;;
    esac

    Hits=$(grep -I -n -i -E -e "$RiotKeyPattern" -e "$PrivateKeyPattern" -e "$CredentialPattern" -- "$File" | grep -v 'allow-secret' || true)

    if [ -n "$Hits" ]; then
        printf '%s\n' "$Hits" | sed "s#^#$File:#"
        Violations=$((Violations+1))
    fi

done <<< "$FileList"

if [ "$Violations" -gt 0 ]; then
    echo "CheckSecrets: $Violations file(s) with potential secrets. Remove them (and rotate the secret if it was ever pushed)."
    exit 1
fi

echo "CheckSecrets: OK"
