# NutriTrack

A calorie counter built as the capstone for a 12-week .NET + AI-200 study plan. The goal is learning, not shipping fast.

## How Claude Code should work in this repo
- **I write the C# logic myself.** Do not write feature code, solve exercises or paste full implementations.
- Give hints, ask guiding questions, explain concepts and review code **after** I have written it.
- When reviewing, point out bugs and better approaches, and explain why. I decide what to change.
- Claude Code may do setup work: CLI commands, project and config files, Docker, Azure CLI, Bicep.
- Do not commit or push unless I ask. Do not add remotes.
- If I ask for the solution directly, remind me of this rule and offer a hint first.

## Plan
- Source of truth: `12 week ai200 dotnet roadmap nutritrack - revised.docx` (in the parent folder).
- Weeks 1-5: .NET foundation. Weeks 6-11: one AI-200 exam domain per week. Week 12: review.
- Each week: one coding task without AI, one intentionally broken implementation to debug, one production-quality improvement, and the skills tracker updated.

## Stack
- .NET 10, C#, Visual Studio 2026.
- Solution file: `NutriTrack.slnx`.
- Later: ASP.NET Core, EF Core + PostgreSQL, Cosmos DB, Redis, Docker, Azure.

## Structure
- `NutriTrack.Domain` - class library with the core types (Food, MealEntry, DailyLog). No UI or I/O.
- `NutriTrack.Cli` - console app. References `NutriTrack.Domain`.
- More projects (Api, Infrastructure, Tests) are added from Week 2.

## Commands
- Build: `dotnet build`
- Run the console app: `dotnet run --project NutriTrack.Cli`

## Conventions
- Nullable reference types and implicit usings are on.
- Keep domain logic in `NutriTrack.Domain`; keep the CLI thin.
- Small commits, one per day or feature, with clear messages.
