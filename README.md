# NutriTrack

NutriTrack is an AI-assisted nutrition tracking service. It turns everyday food logging into personalised, goal-aware guidance: users log meals, see their daily calories and macros against a personal target, and ask an AI coach questions that are answered from their own meal history.

It is built as the nutrition service of a larger personal operating system ("Life OS"), where goals, tasks, workouts and budget connect. NutriTrack is deliberately one self-contained service that can later sit next to others.

> **Status: early development (2026-12-03).** The architecture, solution structure, CI and tooling are in place. Almost none of the product features exist yet. See [What exists today](#what-exists-today) for an honest list.

It is also the capstone project for studying the Microsoft **AI-200** exam (Developing AI Cloud Solutions on Azure). Each component is chosen to exercise one of the exam's Azure skills, so the stack favours Azure services used directly through their SDKs.

## The problem

People trying to eat well struggle with tedious meal logging, nutrition data scattered across places, and advice that ignores their own habits and goals.

## What NutriTrack will do

Target product (planned, not built):

- **Log meals** by typing, for example "two eggs and toast". Photo logging is out of scope for now.
- **Track daily totals** of calories and macros against a personal target.
- **Search foods by meaning** (semantic search over a food catalogue), not only by exact words.
- **Answer questions from the user's own data** with an AI coach that uses retrieval-augmented generation (RAG) over the food catalogue and the user's meal history.
- **Publish and consume events** so other services can react: it publishes `MealLogged` and `DailyGoalReached`, and consumes targets such as `CalorieTargetSet`.

## What exists today

| Part | State |
|---|---|
| Console prototype (`NutriTrack.Cli`) | Works: reads meal names and calories in a loop and prints the daily total. It still uses `int.Parse`, so bad input crashes it. |
| Domain (`NutriTrack.Domain`) | `Food`, `MealEntry` (nutrition snapshot) and `DailyLog` (derived totals, rounded once at 2 dp) with their rules and error codes. No dependencies, no persistence yet. See [docs/domain-model.md](docs/domain-model.md). |
| API (`NutriTrack.Api`) | Empty ASP.NET Core template. |
| Worker (`NutriTrack.Worker`) | Empty .NET worker template. |
| Infrastructure libraries (`Postgres`, `Cosmos`, `Redis`, `Messaging`) | Empty class libraries with the right references. |
| Tests (`NutriTrack.Tests`) | xUnit tests for every domain rule, error code and the rounding rule, plus guards that keep the Domain dependency-free and immutable. Every run reports all failures (no fail-fast). Rule-to-test map: [docs/domain-test-map.md](docs/domain-test-map.md). |
| Angular UI (`NutriTrack.Web`) | Angular 22 starter app with a dev proxy to the API. No screens designed yet. |
| Container | Two-stage Dockerfile for the CLI; the image builds and runs. |
| Local services | `docker-compose.yml` for PostgreSQL (with pgvector), Redis and Azurite. |
| CI | GitHub Actions: build and test for .NET and for the Angular app. The .NET job uploads test results and reports Domain coverage in the job summary (no threshold). |
| Azure | Not deployed. Container registry and image tagging were practised in a lab, not for NutriTrack itself. |
| AI, search, caching, messaging | Not started. |

## Architecture in brief

```
Angular UI --> Meals API (ASP.NET Core) --> PostgreSQL + pgvector   food catalogue, semantic search
                    |                   --> Cosmos DB               meal logs, coach chat history
                    |                   --> Redis                   cache, semantic cache
                    |                   --> Service Bus             queues, topics
                    +--> Worker (Container Apps, scaled by KEDA)
Azure Functions (quick-log, triggers, timers) --> API
Key Vault + App Configuration for secrets and settings; OpenTelemetry + Application Insights for tracing
```

Code structure: `Domain` has no dependencies and no I/O. `Api`, `Cli`, `Worker` and `Tests` depend on `Domain`. One `Infrastructure.*` library per data store implements interfaces the Domain defines. Infrastructure libraries never reference each other or the API.

Full detail, component table, build order and decisions: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

Domain model (snapshot, one log per user and date, rounding rule, error codes): [docs/domain-model.md](docs/domain-model.md).

Rule → test map (which test enforces each domain rule and error code): [docs/domain-test-map.md](docs/domain-test-map.md).

Project reference boundaries (allowed graph, enforced at build time by `Directory.Build.targets`): [docs/architecture/modular-monolith-boundaries.md](docs/architecture/modular-monolith-boundaries.md).

### Rules for a service in a larger platform

1. NutriTrack owns its data; other services use only its API and events.
2. Identity comes from a token; every record carries a user ID.
3. The API is versioned (`/v1/`) and documented with OpenAPI.
4. Events are a second, versioned contract (plain JSON messages on Service Bus).
5. Services share contracts, never code.
6. NutriTrack has its own image, configuration and deployment.

NutriTrack stays one clean service. Microservice boundaries belong between Life OS domains, not inside NutriTrack.

## Tech stack

| Area | Choice |
|---|---|
| Frontend | Angular, TypeScript, SCSS |
| Backend | ASP.NET Core on .NET 10 (C#) |
| AI service and Azure Functions | Python (planned; the C# plus Python split is not final) |
| Data | PostgreSQL + pgvector, Azure Cosmos DB for NoSQL, Azure Managed Redis |
| Messaging and events | Azure Service Bus, Azure Event Grid |
| Hosting | Azure Container Registry, Container Apps, AKS and App Service (for labs) |
| Secrets, config, observability | Key Vault, App Configuration, OpenTelemetry, Application Insights, KQL |
| CI/CD and infrastructure | GitHub Actions; Bicep for repeatable Azure resources |

## Repository layout

| Path | What it is |
|---|---|
| `NutriTrack.Domain` | Core types and rules: `Food`, `MealEntry`, `DailyLog` |
| `NutriTrack.Cli` | Console prototype |
| `NutriTrack.Api` | HTTP API |
| `NutriTrack.Worker` | Background worker (queue consumer) |
| `NutriTrack.Infrastructure.*` | One library per store: Postgres, Cosmos, Redis, Messaging |
| `NutriTrack.Tests` | xUnit tests |
| `NutriTrack.Web` | Angular UI |
| `docs/` | Architecture, decision records (`docs/adr/`), repo setup, container manual |
| `Dockerfile`, `docker-compose.yml` | CLI image; local PostgreSQL, Redis, Azurite |
| `.github/workflows/ci.yml` | Build and test |

## Getting started

Requires the .NET 10 SDK (pinned in `global.json`), Node.js and Docker Desktop.

```bash
dotnet build                          # build the solution
dotnet test                           # run the tests
dotnet run --project NutriTrack.Cli   # run the console prototype
dotnet run --project NutriTrack.Api   # run the API (http://localhost:5156)
```

```bash
cd NutriTrack.Web
npm install
npm start                             # Angular dev server on http://localhost:4200
```

```bash
cp .env.example .env                  # set a local PostgreSQL password
docker compose up -d                  # PostgreSQL, Redis, Azurite
docker build -t nutritrack-cli .      # build the CLI image
```

## Decisions so far

- Angular for the UI. A design (screens) still has to be done.
- The earlier scaffold with LiteDB and Blazor was dropped.
- GitHub is the primary host; an Azure DevOps mirror is planned.
- Several infrastructure projects, one per data store.
- Photo logging is out of scope for now.
- Service Bus with plain JSON messages for events.

## Principles

- No secrets in the repository. Locally they live in a git-ignored `.env`; in Azure, in Key Vault via managed identity.
- Develop against local services first and use Azure for short labs, then delete the resources. Money is limited.
- Keep domain logic in `NutriTrack.Domain` and the entry points thin.

## Not decided or not done

- Whether the AI service and Functions are written in Python, or everything stays in C#.
- The UI design.
- Authentication details beyond "identity comes from a token".
- Any compliance claims. No compliance work has been done.
