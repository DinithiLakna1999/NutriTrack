# NutriTrack

A calorie counter built as the capstone for a 12-week .NET + AI-200 study plan. The goal is learning, not shipping fast.

## Prerequisites

- .NET SDK 10.0.100 or a later 10.0 feature-band SDK. `global.json` pins the floor, allows `latestFeature`, and rejects prereleases.
- No Node.js or npm installation is required. The web client is pure Blazor WebAssembly and has no `package.json`.

## Projects

| Project | Purpose | References |
|---|---|---|
| `NutriTrack.Domain` | Core entities, value objects, and domain rules. No UI or I/O. | None |
| `NutriTrack.Persistence` | LiteDB repository implementation and persistence registration. | `NutriTrack.Domain` |
| `NutriTrack.Api` | ASP.NET Core API with Swagger, CORS, health checks, and LiteDB registration. | `NutriTrack.Domain`, `NutriTrack.Persistence` |
| `NutriTrack.Web` | Blazor WebAssembly dashboard shell. Calls the API over HTTP only. | None |
| `NutriTrack.Cli` | Console learning harness. | `NutriTrack.Domain` |

`NutriTrack.slnx` is the only solution file.

## Dependency direction

`NutriTrack.Domain` has no project or package references. `NutriTrack.Persistence` depends on Domain, `NutriTrack.Api` depends on Domain and Persistence, and `NutriTrack.Cli` depends on Domain only. `NutriTrack.Web` has no project references: it calls the API over HTTP using `ApiBaseUrl` from `NutriTrack.Web/wwwroot/appsettings.json`. Do not add a ProjectReference from Web to Api or from Domain to any infrastructure project.

## Commands

- Restore: `dotnet restore NutriTrack.slnx`
- Build: `dotnet build NutriTrack.slnx`
- Release build: `dotnet build NutriTrack.slnx -c Release -p:CI=true`
- Verify formatting: `dotnet format NutriTrack.slnx --verify-no-changes --no-restore`
- Run the API: `dotnet run --project NutriTrack.Api --launch-profile http` (http://localhost:5135)
- Run the web app: `dotnet run --project NutriTrack.Web --launch-profile http` (http://localhost:5199)
- Run the console app: `dotnet run --project NutriTrack.Cli`
- Check the architecture graph: `bash scripts/check-architecture.sh`

## Architecture records

- The story-mandated record remains at `docs/architecture/0001-zero-cost-tooling-rationale.md`.
- New decisions use timestamped filenames under `docs/adr/`: `YYYYMMDDHHMMSS-kebab-title.md`. Cite them by filename with the slug, never by a bare number.
- The naming rules are documented in `docs/adr/README.md`.

## Conventions

- Nullable reference types and implicit usings are on in every project.
- Warnings are errors. Keep the build at zero warnings.
- Keep domain logic in `NutriTrack.Domain`; keep infrastructure out of it.
- Small commits, one per feature or meaningful unit, with clear messages.
