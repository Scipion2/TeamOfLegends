#!/usr/bin/env bash
# Checks that every project only references the projects the architecture allows (see docs/decisions/0001).
#   libs/*               reference nothing (they are independent and reusable)
#   LolTeam.Contracts    references nothing
#   LolTeam.Core         -> Contracts
#   LolTeam.Stats        -> Contracts, Core
#   LolTeam.Client       -> ApiDataBridge, ApiConnector, Contracts, Core, Stats   (never AuthKit: it is for the server only)
#   tests/*              may reference anything except the server
# Usage: scripts/CheckProjectReferences.sh   (checks every tracked or untracked-but-not-ignored *.csproj)

set -u

# Allowed references, one line per project: "ProjectName: Allowed1 Allowed2 ...". A project absent from the list is refused.
Allowed='
ApiDataBridge:
ApiConnector:
AuthKit:
LolTeam.Contracts:
LolTeam.Core: LolTeam.Contracts
LolTeam.Stats: LolTeam.Contracts LolTeam.Core
LolTeam.Client: ApiDataBridge ApiConnector LolTeam.Contracts LolTeam.Core LolTeam.Stats
'

Violations=0

# Tests are named after the project they test (X.Tests); they may reference any project except the server.
GetAllowedFor() {

    local Name="$1"

    case "$Name" in
        *.Tests) echo "ANY"; return ;;
    esac

    printf '%s\n' "$Allowed" | awk -F': *' -v Name="$Name" '$1==Name { print $2; found=1 } END { if (!found) print "UNKNOWN" }'

}

Projects=$(git ls-files --cached --others --exclude-standard '*.csproj')

while IFS= read -r Project; do

    [ -z "$Project" ] && continue

    Name=$(basename "$Project" .csproj)
    Permitted=$(GetAllowedFor "$Name")

    if [ "$Permitted" = "UNKNOWN" ]; then
        echo "$Project: project '$Name' is not declared in scripts/CheckProjectReferences.sh"
        Violations=$((Violations+1))
        continue
    fi

    # Extract the referenced project names from <ProjectReference Include="..\..\x\Y.csproj" />.
    References=$(grep -o 'ProjectReference[[:space:]]*Include="[^"]*"' "$Project" | sed -E 's/.*Include="([^"]*)"/\1/' | tr '\\' '/' | xargs -r -n1 basename | sed 's/\.csproj$//')

    for Reference in $References; do

        if [ "$Permitted" = "ANY" ]; then
            continue
        fi

        case " $Permitted " in
            *" $Reference "*) ;;
            *)
                echo "$Project: '$Name' must not reference '$Reference'"
                Violations=$((Violations+1))
                ;;
        esac

    done

done <<< "$Projects"

if [ "$Violations" -gt 0 ]; then
    echo "CheckProjectReferences: $Violations violation(s)"
    exit 1
fi

echo "CheckProjectReferences: OK"
