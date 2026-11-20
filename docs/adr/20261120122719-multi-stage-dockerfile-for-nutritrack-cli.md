# Multi-stage Dockerfile for NutriTrack.Cli

## Status
Accepted

## Context
The roadmap calls for preparing NutriTrack.Cli for a future Azure deployment while keeping the
production image lightweight (NFR1: the final image must contain only necessary runtime
artifacts). The CLI depends on NutriTrack.Domain via a relative `ProjectReference`, so the build
context must preserve that sibling directory layout. The story's assumption was that .NET 10
base images might still be preview/RC and that a fallback tag could be needed.

## Decision
Use a two-stage Dockerfile:
- Build stage: `mcr.microsoft.com/dotnet/sdk:10.0`, copying `NutriTrack.Cli/NutriTrack.Cli.csproj`
  and `NutriTrack.Domain/NutriTrack.Domain.csproj` (preserving their subdirectories) and running
  `dotnet restore` before copying the rest of the source, then `dotnet publish -c Release
  --no-restore` to `/app/publish`.
- Final stage: `mcr.microsoft.com/dotnet/runtime:10.0` (not `aspnet`, since the CLI has no
  HTTP/web surface), copying only the publish output and entrypointing via
  `dotnet NutriTrack.Cli.dll`.

Both tags were confirmed published as GA, Linux multi-arch images as of 2026-11-20, so no
preview/RC fallback was needed. Both are pinned to the floating major.minor tag `10.0` rather
than an exact patch version or a digest.

## Consequences
- The `10.0` tag will silently pick up future patch-level servicing updates to the SDK and
  runtime. This is an accepted trade-off for a learning project with no CI/CD yet; revisit with
  digest-pinning once a CI/CD pipeline is introduced.
- Alpine/chiseled runtime variants were considered (smaller, more locked-down images) but
  explicitly deferred: they ship without a shell, which complicates debugging while learning, and
  none of the story's acceptance criteria or NFRs require them.
- A non-root `USER` directive and `EXPOSE` were considered and declined for now, since the CLI is
  a non-networked console application at this stage of the roadmap. Both are candidates for a
  future ADR once the roadmap reaches actual Azure deployment.
- The accompanying root `.dockerignore` keeps build artifacts (`bin/`, `obj/`), VCS metadata
  (`.git/`), IDE state (`.vs/`, `.vscode/`, `.idea/`), and local secrets (`.env`) out of the build
  context sent to the daemon. This was verified empirically in an isolated worktree: with tens of
  megabytes of dummy files planted under those paths, `docker build --progress=plain` reported a
  build context transfer of a few hundred bytes, and the build still completed to image export.
