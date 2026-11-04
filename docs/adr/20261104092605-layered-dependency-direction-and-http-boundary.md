# Layered dependency direction and the HTTP boundary

- Status: Accepted
- Date: 2026-11-04

## Context

Story 9 requires a layered solution with Domain, Persistence, Api, Web, and the existing Cli project. A clean dependency graph prevents infrastructure concerns from leaking into the domain and prevents the browser client from becoming a compile-time consumer of server internals. The repository already uses `NutriTrack.slnx`, and a second solution file would make a bare `dotnet build` ambiguous.

## Decision

`NutriTrack.slnx` remains the only solution file. The project graph is exactly: Domain has no project or package references; Persistence references Domain; Api references Domain and Persistence; Cli references Domain; Web has no project references and calls Api over HTTP using the `ApiBaseUrl` configured in `NutriTrack.Web/wwwroot/appsettings.json`. `scripts/check-architecture.sh` derives the project population from `NutriTrack.slnx` and verifies the exact declared `ProjectReference` and `PackageReference` sets, including reach, over-reach, and contribution checks. The CI workflow runs that guard.

## Consequences

- Web-to-API is a network contract rather than a CLR dependency, so the Web project cannot accidentally consume server assemblies.
- Adding a project reference or package outside the expected set fails the architecture guard.
- A new project in the solution must be classified in the guard, or CI fails.
- Domain stays free of ASP.NET Core, LiteDB, EF Core, and other infrastructure packages.
