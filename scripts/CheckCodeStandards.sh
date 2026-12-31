#!/usr/bin/env bash
# Checks C# sources against the project coding standards:
#   - no 'var'                      (explicit types)
#   - no 'while' / 'do' / 'foreach' (only for(;;); 'await foreach' is allowed)
#   - no '///' XML comments         (plain '//' only)
#   - no leading or trailing underscore in identifiers
#   - braces on their own line      (Allman style: nothing before an opening brace on its line)
#   - blank line right after '{' and right before '}'
# Usage: scripts/CheckCodeStandards.sh [file ...]   (default: every tracked *.cs file)
# A line containing "allow-standard" is exempt (e.g. a 'var' that is mandatory for an anonymous type).
# Limits: this is a line-based check, not a parser; multi-line strings and verbatim strings are not handled.

set -u

if [ "$#" -gt 0 ]; then
    FileList=$(printf '%s\n' "$@")
else
    FileList=$(git ls-files '*.cs')
fi

Violations=0

while IFS= read -r File; do

    case "$File" in *.cs) ;; *) continue ;; esac
    [ -f "$File" ] || continue

    Result=$(awk -v File="$File" '
        {
            Raw = $0
            Exempt = (Raw ~ /allow-standard/)
            IsBlank = (Raw ~ /^[ \t]*$/)

            if (Raw ~ /^[ \t]*\/\/\//) {
                if (!Exempt)
                    printf "%s:%d: XML documentation comment (///) is forbidden, use //\n", File, NR
                PrevOpen = 0
                PrevBlank = 0
                next
            }

            Line = Raw
            gsub(/"([^"\\]|\\.)*"/, "\"\"", Line)
            sub(/\/\/.*$/, "", Line)
            Trim = Line
            gsub(/^[ \t]+|[ \t]+$/, "", Trim)

            if (!Exempt) {
                if (Line ~ /(^|[^A-Za-z0-9_])var[ \t]+[A-Za-z_(]/)
                    printf "%s:%d: \047var\047 is forbidden, use an explicit type\n", File, NR
                if (Line ~ /(^|[^A-Za-z0-9_])while[ \t]*[(]/)
                    printf "%s:%d: \047while\047 is forbidden, use for(;;)\n", File, NR
                if (Line ~ /(^|[^A-Za-z0-9_])do[ \t]*([{]|$)/)
                    printf "%s:%d: \047do\047 is forbidden, use for(;;)\n", File, NR
                if (Line ~ /(^|[^A-Za-z0-9_])foreach[ \t]*[(]/ && Line !~ /await[ \t]+foreach/)
                    printf "%s:%d: \047foreach\047 is forbidden, use for(;;) (only await foreach is allowed)\n", File, NR
                if (Line ~ /[A-Za-z0-9]_([^A-Za-z0-9_]|$)/)
                    printf "%s:%d: identifier with a trailing underscore\n", File, NR
                if (Line ~ /(^|[^A-Za-z0-9_])_[A-Za-z]/)
                    printf "%s:%d: identifier with a leading underscore\n", File, NR

                if (Trim ~ /[^ \t].*[{]$/)
                    printf "%s:%d: opening brace must be alone on its line\n", File, NR
                if (PrevOpen && !IsBlank)
                    printf "%s:%d: a blank line must follow an opening brace\n", File, NR
                if (Trim ~ /^[}][;,)]*$/ && !PrevBlank)
                    printf "%s:%d: a blank line must precede a closing brace\n", File, NR
            }

            PrevOpen = (Trim == "{")
            PrevBlank = IsBlank
        }
    ' "$File")

    if [ -n "$Result" ]; then
        printf '%s\n' "$Result"
        Violations=$((Violations+1))
    fi

done <<< "$FileList"

if [ "$Violations" -gt 0 ]; then
    echo "CheckCodeStandards: $Violations file(s) with violations."
    exit 1
fi

echo "CheckCodeStandards: OK"
