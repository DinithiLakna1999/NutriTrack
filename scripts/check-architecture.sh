#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$repo_root"

solution="NutriTrack.slnx"
checks=0

fail() {
    printf 'architecture check failed: %s\n' "$*" >&2
    exit 1
}

expected_references() {
    case "$1" in
        NutriTrack.Domain|NutriTrack.Web)
            ;;
        NutriTrack.Persistence|NutriTrack.Cli)
            printf '%s\n' NutriTrack.Domain
            ;;
        NutriTrack.Api)
            printf '%s\n' NutriTrack.Domain NutriTrack.Persistence
            ;;
        *)
            return 1
            ;;
    esac
}

expected_packages() {
    case "$1" in
        NutriTrack.Domain|NutriTrack.Cli)
            ;;
        NutriTrack.Persistence)
            printf '%s\n' \
                LiteDB \
                Microsoft.Extensions.DependencyInjection.Abstractions \
                Microsoft.Extensions.Options.ConfigurationExtensions
            ;;
        NutriTrack.Api)
            printf '%s\n' Swashbuckle.AspNetCore
            ;;
        NutriTrack.Web)
            printf '%s\n' \
                Microsoft.AspNetCore.Components.WebAssembly \
                Microsoft.AspNetCore.Components.WebAssembly.DevServer
            ;;
        *)
            return 1
            ;;
    esac
}

actual_references() {
    local csproj="$1"

    sed -n 's/.*<ProjectReference[[:space:]]\+Include="\([^"]*\)".*/\1/p' "$csproj" |
        while IFS= read -r reference; do
            reference="${reference//\\//}"
            reference="${reference##*/}"
            printf '%s\n' "${reference%.csproj}"
        done |
        sort -u
}

actual_packages() {
    local csproj="$1"

    sed -n 's/.*<PackageReference[[:space:]]\+Include="\([^"]*\)".*/\1/p' "$csproj" |
        sort -u
}

check_set() {
    local project="$1"
    local kind="$2"
    local expected="$3"
    local actual="$4"
    local missing
    local extra

    missing="$(comm -23 \
        <(printf '%s\n' "$expected" | sed '/^$/d' | sort -u) \
        <(printf '%s\n' "$actual" | sed '/^$/d' | sort -u))"

    extra="$(comm -13 \
        <(printf '%s\n' "$expected" | sed '/^$/d' | sort -u) \
        <(printf '%s\n' "$actual" | sed '/^$/d' | sort -u))"

    if [[ -n "$missing" ]]; then
        fail "REACH: $project is missing expected $kind: $missing"
    fi

    if [[ -n "$extra" ]]; then
        fail "OVER-REACH: $project has unexpected $kind: $extra"
    fi

    checks=$((checks + 1))
}

[[ -f "$solution" ]] || fail "missing $solution"

mapfile -t project_paths < <(
    sed -n 's/.*<Project[[:space:]]\+Path="\([^"]*\)".*/\1/p' "$solution"
)

(( ${#project_paths[@]} > 0 )) || fail "no projects found in $solution"

project_names=()
for project_path in "${project_paths[@]}"; do
    [[ -f "$project_path" ]] || fail "solution project does not exist: $project_path"
    project_names+=("$(basename "$project_path" .csproj)")
done

duplicate_names="$(printf '%s\n' "${project_names[@]}" | sort | uniq -d)"
[[ -z "$duplicate_names" ]] || fail "duplicate solution project names: $duplicate_names"

required_projects=(NutriTrack.Api NutriTrack.Cli NutriTrack.Domain NutriTrack.Persistence NutriTrack.Web)
solution_projects="$(printf '%s\n' "${project_names[@]}" | sort)"
expected_project_list="$(printf '%s\n' "${required_projects[@]}" | sort)"

if [[ "$solution_projects" != "$expected_project_list" ]]; then
    missing_projects="$(comm -23 \
        <(printf '%s\n' "$expected_project_list") \
        <(printf '%s\n' "$solution_projects"))"
    extra_projects="$(comm -13 \
        <(printf '%s\n' "$expected_project_list") \
        <(printf '%s\n' "$solution_projects"))"

    [[ -z "$missing_projects" ]] || fail "missing required projects: $missing_projects"
    [[ -z "$extra_projects" ]] || fail "unclassified solution projects: $extra_projects"
fi

for index in "${!project_names[@]}"; do
    project_name="${project_names[$index]}"
    project_path="${project_paths[$index]}"

    if ! expected_project_references="$(expected_references "$project_name")"; then
        fail "unclassified project: $project_name"
    fi

    if ! expected_project_packages="$(expected_packages "$project_name")"; then
        fail "unclassified project: $project_name"
    fi

    check_set \
        "$project_name" \
        "project references" \
        "$expected_project_references" \
        "$(actual_references "$project_path")"

    check_set \
        "$project_name" \
        "packages" \
        "$expected_project_packages" \
        "$(actual_packages "$project_path")"
done

expected_checks=$((${#project_names[@]} * 2))
if (( checks != expected_checks )); then
    fail "CONTRIBUTION: checked $checks sets across ${#project_names[@]} projects; expected $expected_checks"
fi

printf 'Architecture check passed: %d projects, %d exact set comparisons.\n' \
    "${#project_names[@]}" \
    "$checks"
