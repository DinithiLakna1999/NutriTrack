#!/usr/bin/env bash
# End-to-end check of the modular-monolith boundary guard in Directory.Build.targets (Story 62).
#
# What it does:
#   1. Copies the repository (tracked and untracked-but-not-ignored files, so uncommitted edits
#      are included; NutriTrack.Web, bin and obj are left out) into a temporary directory.
#   2. For each scenario, adds a reference to one project file IN THE COPY, runs dotnet, and checks
#      the exit code and the output. The project file is restored before the next scenario.
#   3. Deletes the copy on exit, even when a scenario fails or you press Ctrl+C.
#
# Your working tree is never modified. Run it from anywhere inside the repository:
#   scripts/verify-boundaries.sh
# It is not run by CI; the tests in NutriTrack.Tests/Architecture/BoundaryGuard*Tests.cs are.
# See docs/architecture/modular-monolith-boundaries.md.

set -euo pipefail

repo_root="$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT

export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 MSBUILDTERMINALLOGGER=off

echo "Copying the repository to $tmp ..."
(
    cd "$repo_root"
    git ls-files -z --cached --others --exclude-standard \
        | grep -zvE '^NutriTrack\.Web/|(^|/)(bin|obj)/' \
        | tar --null -T - -cf - \
        | tar -xf - -C "$tmp"
)
cd "$tmp"

failures=0
log="$tmp/.scenario.log"

# add_reference <project name> <item xml>: inserts an ItemGroup before </Project> in the copy.
add_reference() {
    local file="$1/$1.csproj"
    cp "$file" "$file.pristine"
    sed -i "s#</Project>#  <ItemGroup>$2</ItemGroup>\n</Project>#" "$file"
}

restore_projects() {
    local pristine
    for pristine in */*.csproj.pristine; do
        [ -e "$pristine" ] && mv "$pristine" "${pristine%.pristine}"
    done
    return 0
}

project_ref() {
    echo "<ProjectReference Include=\"..\\\\$1\\\\$1.csproj\" />"
}

# scenario <name> <expect: fail|pass> <expected text or ''> <dotnet args...>
scenario() {
    local name="$1" expect="$2" text="$3"
    shift 3
    local status=0
    dotnet "$@" -nodeReuse:false >"$log" 2>&1 || status=$?

    local ok=1
    if [ "$expect" = fail ] && [ "$status" -eq 0 ]; then ok=0; fi
    if [ "$expect" = pass ] && [ "$status" -ne 0 ]; then ok=0; fi
    if [ -n "$text" ] && ! grep -qF -- "$text" "$log"; then ok=0; fi
    if grep -q "MSB4006" "$log"; then ok=0; fi

    if [ "$ok" -eq 1 ]; then
        echo "PASS  $name"
    else
        echo "FAIL  $name (exit $status)"
        sed 's/^/      /' "$log" | tail -n 20
        failures=$((failures + 1))
    fi
    restore_projects
}

violation="NutriTrack boundary violation:"

add_reference NutriTrack.Domain "$(project_ref NutriTrack.Api)"
scenario "1. Domain -> Api fails the solution build (no MSB4006)" fail \
    "$violation NutriTrack.Domain must not reference project 'NutriTrack.Api'. Remove the ProjectReference." \
    build NutriTrack.slnx

add_reference NutriTrack.Domain '<PackageReference Include="Azure.Identity" Version="1.11.4" />'
scenario "2. Domain + Azure.Identity fails the Domain build" fail \
    "$violation NutriTrack.Domain must not reference package 'Azure.Identity'. Remove the PackageReference." \
    build NutriTrack.Domain/NutriTrack.Domain.csproj

add_reference NutriTrack.Infrastructure.Postgres "$(project_ref NutriTrack.Infrastructure.Cosmos)"
scenario "3. Postgres -> Cosmos fails" fail \
    "$violation NutriTrack.Infrastructure.Postgres must not reference project 'NutriTrack.Infrastructure.Cosmos'. Infrastructure libraries may reference NutriTrack.Domain only." \
    build NutriTrack.slnx

add_reference NutriTrack.Infrastructure.Redis "$(project_ref NutriTrack.Api)"
scenario "4. Redis -> Api fails" fail \
    "$violation NutriTrack.Infrastructure.Redis must not reference project 'NutriTrack.Api'. Infrastructure libraries may reference NutriTrack.Domain only." \
    build NutriTrack.slnx

add_reference NutriTrack.Worker "$(project_ref NutriTrack.Api)"
scenario "5. Worker -> Api fails" fail \
    "$violation NutriTrack.Worker must not reference project 'NutriTrack.Api'. Entry points (NutriTrack.Api, NutriTrack.Worker, NutriTrack.Cli) must not reference each other." \
    build NutriTrack.slnx

add_reference NutriTrack.Infrastructure.Postgres "$(project_ref NutriTrack.Infrastructure.Cosmos)"
scenario "6. Postgres -> Cosmos passes with -p:_NutriTrackBoundaryCheckEnabled=false" pass "" \
    build NutriTrack.Infrastructure.Postgres/NutriTrack.Infrastructure.Postgres.csproj -p:_NutriTrackBoundaryCheckEnabled=false

scenario "7. The unmodified solution builds" pass "" \
    build NutriTrack.slnx

add_reference NutriTrack.Infrastructure.Postgres "$(project_ref NutriTrack.Infrastructure.Cosmos)"
dotnet test NutriTrack.slnx -nodeReuse:false >"$log" 2>&1 && test_status=0 || test_status=$?
if [ "$test_status" -ne 0 ] && grep -qF "$violation" "$log" && ! grep -qE '^(Passed|Failed)!' "$log"; then
    echo "PASS  8. dotnet test with Postgres -> Cosmos fails before any test runs"
else
    echo "FAIL  8. dotnet test with Postgres -> Cosmos (exit $test_status)"
    sed 's/^/      /' "$log" | tail -n 20
    failures=$((failures + 1))
fi
restore_projects

if [ "$failures" -ne 0 ]; then
    echo "$failures scenario(s) failed."
    exit 1
fi
echo "All scenarios passed."
