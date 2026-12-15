# Modular-monolith reference boundaries

NutriTrack is one service built from several projects. Which project may reference which is a
rule, not a habit: the root `Directory.Build.targets` checks it on every restore and build, and
fails with an error that names the project and the reference to remove (Story 62).

Decision record: ADR
[`20261215122123-module-reference-boundaries-are-enforced-by-a-directory-build-targets-guard`](../adr/20261215122123-module-reference-boundaries-are-enforced-by-a-directory-build-targets-guard.md).
Code structure overview: [ARCHITECTURE.md, section 5](../ARCHITECTURE.md#5-code-structure).

## Allowed reference graph

| Project | May reference | Must not reference | Checked by |
|---|---|---|---|
| `NutriTrack.Domain` | nothing | any project, any package | `_NutriTrackNoReferences` |
| `NutriTrack.Infrastructure.*` | the `NutriTrack.Domain` project; packages | any other project (sibling infrastructure, Api, Worker, Cli) | `_NutriTrackInfrastructurePrefix` |
| `NutriTrack.Api`, `NutriTrack.Worker`, `NutriTrack.Cli` | Domain, any `Infrastructure.*`, packages | each other | `_NutriTrackEntryPoints` |
| `NutriTrack.Tests` | anything | - | exempt: `_NutriTrackExempt` |
| any other project | anything | - | not checked |

```
NutriTrack.Tests ─────► anything (exempt)

NutriTrack.Api ────┐
NutriTrack.Worker ─┼──► NutriTrack.Infrastructure.* ──► NutriTrack.Domain ──► (nothing)
NutriTrack.Cli ────┘                  │                        ▲
       │                              └─── packages allowed    │
       └───────────────────────────────────────────────────────┘

Forbidden: Api ◄─► Worker ◄─► Cli (any direction)
           Infrastructure.X ──► Infrastructure.Y, Api, Worker or Cli
           Domain ──► any project or package
```

Today the Api references the Domain and all four infrastructure libraries, the Worker references
the Domain and `Infrastructure.Messaging`, and the Cli references the Domain. All of that is allowed.

## How the guard works

`Directory.Build.targets` is imported into every project after the project file, so every
`ProjectReference` and `PackageReference` is known when the target `_NutriTrackValidateBoundaries`
runs.

1. **Classify the project** by `$(MSBuildProjectName)` (kept in `_NutriTrackThisProject`). Domain,
   entry points and the exemption are exact names in the item lists `_NutriTrackNoReferences`,
   `_NutriTrackEntryPoints` and `_NutriTrackExempt`. Infrastructure is any name that starts with
   `_NutriTrackInfrastructurePrefix` (`NutriTrack.Infrastructure.`, including the dot), ignoring
   case. The exemption wins over every other rule.
2. **Normalise references** to the file name without extension (`%(Filename)`), so
   `..\NutriTrack.Api\NutriTrack.Api.csproj`, `../nutritrack.api/NUTRITRACK.API.csproj` and an
   absolute path are treated the same way. Comparisons ignore case.
3. **Collect every violation**, then report one error per violation. The last one is a plain error
   that stops the build; the others continue so the whole list appears in one run. The error points
   at the offending `.csproj`.

It runs before two targets:

- `PrepareForBuild`: the start of every build, before compilation. This covers `dotnet build`,
  CI's `dotnet build --no-restore` and the build inside `dotnet test`.
- `_GenerateRestoreProjectPathWalk`: NuGet restore's walk of the project graph. A forbidden
  reference often creates a cycle (Domain -> Api, while the Api already references the Domain), and
  restore rejects a cycle with `MSB4006` before `PrepareForBuild` runs. Hooking the walk means the
  developer sees the boundary error instead.

The target only evaluates properties and items and calls the `Error` task: no file access, no
`Exec`, no inline task, no package. That keeps it deterministic and fast (well under a second;
NFR1's budget is 200 ms on a warm build).

CI needs no change: `.github/workflows/ci.yml` already runs restore, build and test, and each of
those runs the guard.

## Why enforcement lives in the build

| Option | Why not (or not alone) |
|---|---|
| NetArchTest / ArchUnitNET tests | Inspect compiled assemblies, so a violation is found only after compiling, and only by a test run. Adds a test-only package. |
| Roslyn analyzer | Must be added as a package to every project, including the Domain, which must stay dependency-free. |
| ADR or written convention | Nothing checks it, so it drifts. |
| PR review | Depends on the reviewer noticing a one-line csproj change. |
| **`Directory.Build.targets` guard** | **Chosen.** Covers every project with no package, fails at the moment the reference is added, and prints the fix. |

The tests in `NutriTrack.Tests/Architecture/DomainBoundaryTests.cs` stay as defence in depth for
the Domain: they also check its compiled references and source namespaces, and its project file for
`FrameworkReference`.

## Reproduce a failure locally

1. Add a forbidden reference, for example in `NutriTrack.Domain/NutriTrack.Domain.csproj`:

   ```xml
   <ItemGroup>
     <ProjectReference Include="..\NutriTrack.Api\NutriTrack.Api.csproj" />
   </ItemGroup>
   ```

2. Build the solution (the story says `NutriTrack.sln`; this repository uses `NutriTrack.slnx`):

   ```bash
   dotnet build NutriTrack.slnx
   ```

3. The build fails with:

   ```
   .../NutriTrack.Domain/NutriTrack.Domain.csproj : error : NutriTrack boundary violation: NutriTrack.Domain must not reference project 'NutriTrack.Api'. Remove the ProjectReference.
   ```

4. Remove the reference again.

The other messages have the same shape:

```
NutriTrack boundary violation: NutriTrack.Domain must not reference package 'Azure.Identity'. Remove the PackageReference.
NutriTrack boundary violation: NutriTrack.Infrastructure.Postgres must not reference project 'NutriTrack.Infrastructure.Cosmos'. Infrastructure libraries may reference NutriTrack.Domain only.
NutriTrack boundary violation: NutriTrack.Worker must not reference project 'NutriTrack.Api'. Entry points (NutriTrack.Api, NutriTrack.Worker, NutriTrack.Cli) must not reference each other.
```

To check every scenario at once without touching your files, run the verification script from the
repository root (bash; Git Bash or WSL on Windows):

```bash
scripts/verify-boundaries.sh
```

It copies the repository (including uncommitted changes, without `NutriTrack.Web`, `bin` and
`obj`) to a temporary directory, adds each forbidden reference there in turn, checks the result and
deletes the copy on exit. It prints PASS or FAIL per scenario and exits non-zero if any fails. It
needs restored NuGet packages (a normal `dotnet build` once is enough) and is not run by CI; the
build-behaviour tests in `NutriTrack.Tests/Architecture/BoundaryGuardRuleTests.cs` and
`BoundaryGuardBehaviourTests.cs` are, through `dotnet test`.

## Escape hatch

```bash
dotnet build -p:_NutriTrackBoundaryCheckEnabled=false
```

`_NutriTrackBoundaryCheckEnabled` defaults to `true`. Set it to `false` only for tooling or an
experiment you will not commit (for example exploring a new project layout before deciding where it
belongs). Never set it in a project file or in CI: a boundary you switch off is a convention again.

## Extending the rules

- **New infrastructure library** (for example `NutriTrack.Infrastructure.KeyVault`): nothing to
  edit. Its name starts with `_NutriTrackInfrastructurePrefix`, so it is checked automatically. This
  replaces Task 78's instruction to add each library to an enumerated infrastructure item list: the
  story's answered question chose "auto-derive by glob for zero-maintenance".
- **New entry point** (for example the future Azure Functions project): add an item to
  `_NutriTrackEntryPoints`. Until then it is an unknown project and is not checked. Also update the
  entry-point sentence in the error message, which lists the entry points by name.
- **New project that must be exempt:** add an item to `_NutriTrackExempt`. Prefer not to.
- After any change, run `dotnet test` (the build-behaviour tests and
  `BoundaryGuardRuleTests.RuleData_ListedProjects_ExistInTheSolution`) and update this note; a test
  fails if this note cites a `_NutriTrack...` name the targets file does not define.

## Known limitations

- `ProjectReference` with `ReferenceOutputAssembly="false"`, used only to order builds, is still
  rejected for the Domain. The Domain must have no project reference at all; revisit if the need
  arises.
- Conditional references (for example on `$(Configuration)`) are checked for the configuration being
  built only. A reference that appears only in `Release` fails only a `Release` build (CI builds
  `Release`).
- IDEs that do not run restore or `PrepareForBuild` for their design-time view will not show the
  error until you build.
- Projects outside the rules (no exact match and no infrastructure prefix) are not checked.
- `FrameworkReference` is not checked by the guard. For the Domain, `DomainBoundaryTests` already
  fails `dotnet test` on one.
- The restore hook depends on NuGet's internal target name `_GenerateRestoreProjectPathWalk`. If a
  future SDK renames it, a cyclic violation shows `MSB4006` again (the `PrepareForBuild` hook still
  catches non-cyclic ones). `BoundaryGuardBehaviourTests.Restore_DomainApiCycle_ReportsBoundaryErrorInsteadOfMsb4006`
  fails if that happens.
- Restore stops at the first project that fails. If both ends of a cycle break a rule, the second
  end's errors appear only after you fix the first.
- A file named `Directory.Build.targets` lower in the tree would replace this one for the projects
  below it, unless it imports this one.
