# NutriTrack

A calorie counter built as the capstone for a 12-week .NET + AI-200 study plan. The goal is learning, not shipping fast.

## How Claude Code should work in this repo
- **I write the C# logic myself.** Do not write feature code, solve exercises or paste full implementations.
- Give hints, ask guiding questions, explain concepts and review code **after** I have written it.
- When reviewing, point out bugs and better approaches, and explain why. I decide what to change.
- Claude Code may do setup work: CLI commands, project and config files, Docker, Azure CLI, Bicep.
- Do not commit or push unless I ask. Do not add remotes.
- If I ask for the solution directly, remind me of this rule and offer a hint first.
- **Exception, the Angular UI (`NutriTrack.Web`):** the UI is not a learning focus. I build it with AI help, so Claude may write TypeScript, HTML and SCSS there when I ask. The C# rule above still applies everywhere else.

## Plan
- Source of truth: `../ai-200-notes/12-week-ai200-dotnet-roadmap-nutritrack.md`.
- Weeks 1-5: .NET foundation. Weeks 6-11: one AI-200 exam domain per week. Week 12: review.
- Each week: one coding task without AI, one intentionally broken implementation to debug, one production-quality improvement, and the skills tracker updated.

## Stack
- .NET 10, C#, Visual Studio 2026.
- Solution file: `NutriTrack.slnx`.
- Later: ASP.NET Core, EF Core + PostgreSQL, Cosmos DB, Redis, Docker, Azure.

## Container plan
- I am new to Docker, so containerise NutriTrack in this order: local Docker, then Docker Hub, then Azure Container Registry (ACR), then Container Apps.
- Claude may write the Dockerfile and CLI/Azure setup, but should explain each instruction and command so I learn them.
- Steps (decided 2026-10-16):
  1. **Local Docker:** write a Dockerfile, build and run NutriTrack locally. Reference: `../ai-200-notes/Docker/docker guide readme.md`.
  2. **Docker Hub:** push the image to learn registry basics (login, tag, push, pull).
  3. **ACR:** repeat with Azure Container Registry (push, ACR Tasks build, tag by version and digest), then deploy from ACR to Container Apps.
- Goal: compare the two registries by doing both, not just reading.
- Open: choose which project to containerise (Cli now, Api later; the Api is the better long-term fit).

## Structure
- `NutriTrack.Domain` - class library with the core types (Food, MealEntry, DailyLog). No UI or I/O.
- `NutriTrack.Cli` - console app. References `NutriTrack.Domain`.
- `NutriTrack.Api` - ASP.NET Core API (empty scaffold). References `NutriTrack.Domain`. Thin: no database code.
- `NutriTrack.Tests` - xUnit tests. References `NutriTrack.Domain`; will also reference the Api when there is something to test.
- `NutriTrack.Infrastructure.Postgres`, `.Cosmos`, `.Redis`, `.Messaging` - one class library per store (empty scaffolds). Each references `NutriTrack.Domain`; the Api references all four.
- `NutriTrack.Worker` - background worker (Insights worker). References `NutriTrack.Domain` and `NutriTrack.Infrastructure.Messaging`.
- `NutriTrack.Web` - Angular 22 UI (TypeScript, SCSS, routing, no SSR). Talks to the Api over HTTP only; the dev server proxies `/v1` unchanged to `http://localhost:5156` (`proxy.conf.json`). Starter app only; the design (screens) is still to do.
- Not scaffolded yet: the Azure Functions project (needs the Functions Core Tools). See `docs/ARCHITECTURE.md`.
- Dependency rule: `Domain` references nothing. Everything else references `Domain`; Infrastructure libraries never reference each other or the Api. No project references another service's code.
- Solution-wide settings live in `Directory.Build.props`; the SDK is pinned in `global.json`.

## Commands
- Build: `dotnet build`
- Run the console app: `dotnet run --project NutriTrack.Cli`
- Run the API: `dotnet run --project NutriTrack.Api`
- Run the tests: `dotnet test`
- UI (from `NutriTrack.Web`): `npm install` once, then `npm start` (http://localhost:4200), `npm run build`, `npm test -- --watch=false`
- Local services (Postgres, Redis, Azurite): copy `.env.example` to `.env`, then `docker compose up -d`

## Conventions
- Nullable reference types and implicit usings are on.
- Keep domain logic in `NutriTrack.Domain`; keep the CLI thin.
- Small commits, one per day or feature, with clear messages.
