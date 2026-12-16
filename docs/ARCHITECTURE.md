# NutriTrack Architecture (proposal)

Status: **Proposed, 2026-11-26.** Drafted for Dinithi to edit and accept. The open decisions in section 9 were answered in chat on 2026-11-26; each still has to be moved into an ADR in `docs/adr/` before it counts as final.

Source: the component table in `ai-200-notes/12-week-ai200-dotnet-roadmap-nutritrack.md` ("The capstone: NutriTrack"). The goal is learning the AI-200 skills, not shipping fast, so every component exists to exercise one exam skill.

## 1. What NutriTrack is

A calorie counter. A user logs meals by typing ("two eggs and toast") or uploading a photo. The app looks up nutrition data, tracks daily totals against a goal, and an AI coach answers questions from the user's own history.

## 2. Where we are today

| Part | State |
|---|---|
| `NutriTrack.Cli` | 45-line console loop: meal name + calories, prints a total |
| `NutriTrack.Domain` | `Food`, `MealEntry`, `DailyLog` and their rules, no dependencies (see `docs/domain-model.md`) |
| Container | two-stage Dockerfile; image builds and runs locally; ACR push practised in a lab |
| Everything else in section 4 | not started |

The only deployable today is a console app that exits. That is why **no infrastructure is set up yet** (see section 6).

## 3. Context

```mermaid
flowchart LR
    User([User]) --> Web[Client: CLI now, Angular UI later]
    Web --> Api[Meals API<br/>ASP.NET Core]
    Api --> PG[(PostgreSQL<br/>food catalog)]
    Api --> Cosmos[(Cosmos DB<br/>meal logs, chat history)]
    Api --> Redis[(Redis<br/>cache)]
    Api --> SB[[Service Bus<br/>photo-analysis queue]]
    SB --> Worker[Insights worker<br/>Container Apps]
    Fn[Azure Functions<br/>quick-log, photo trigger, weekly timer] --> Api
    Cosmos -- change feed --> Api
    Api --> AI[Azure OpenAI<br/>embeddings + chat]
    Api -. secrets .-> KV[Key Vault / App Configuration]
```

This is the end state. Section 5 says in which order it is built.

## 4. Components and what each one owns

| Component | Owns | Exam skill it exercises | Introduced |
|---|---|---|---|
| **Meals API** (ASP.NET Core) | the public HTTP surface: log a meal, daily totals, coach questions | containers, App Service, Container Apps, AKS | plan Weeks 3-4 |
| **Angular UI** | screens for logging meals and viewing daily totals; talks to the API over HTTP only | none (not an AI-200 skill) | after the API exists; **not yet scheduled** in the 12.5 h plan |
| **PostgreSQL (+ pgvector)** | food catalog (calories, macros), semantic food search, RAG source | data services | Week 5, then Week 11 |
| **Cosmos DB for NoSQL** | meal logs and coach chat history, partitioned by `/userId`; change feed updates daily totals | data services | Weeks 9-10 |
| **Azure Managed Redis** | cache of food lookups and daily summaries (TTL, invalidation), semantic cache for repeated AI questions | data services | Week 12 |
| **Service Bus + Event Grid** | photo-analysis queue with dead-letter queue; `DailyGoalReached` custom event | connect and consume services | Week 13 |
| **Insights worker** (Container Apps) | processes the meal-analysis queue, scales with KEDA on queue length | containers | Weeks 7 and 13 |
| **Azure Functions** | HTTP quick-log, Blob trigger for photos, timer for weekly summaries | connect and consume services | Week 13 |
| **Key Vault + App Configuration** | secrets with rotation via managed identity; settings and the AI-coach feature flag | secure, monitor | Week 14 |
| **Azure AI Foundry (Azure OpenAI)** | embeddings for search and similar meals; chat model for the coach | data services | Weeks 10-11 |
| **OpenTelemetry + Application Insights** | one trace across API, queue, function and database; KQL queries | secure, monitor | Week 14 |

## 5. Code structure

Dependency direction (arrows point to what is depended on):

```
NutriTrack.Cli ─────────────────────────────────────┐
NutriTrack.Tests ───────────────────────────────────┤
NutriTrack.Api ──┬──► Infrastructure.Postgres ──────┤
                 ├──► Infrastructure.Cosmos ────────┼──► NutriTrack.Domain  (no dependencies, no I/O)
                 ├──► Infrastructure.Redis ─────────┤
                 └──► Infrastructure.Messaging ─────┤
NutriTrack.Worker ──► Infrastructure.Messaging ─────┘
```

These boundaries are enforced at build time by the root `Directory.Build.targets`: a forbidden project or package reference fails restore and build with an error naming both sides. Rules, rationale and how to extend them: [architecture/modular-monolith-boundaries.md](architecture/modular-monolith-boundaries.md).

The solution already contains these projects as empty scaffolds (set up on 2026-11-26): `Domain`, `Cli`, `Api`, `Tests`, `Worker`, and the four `Infrastructure.*` libraries. Nothing in them is implemented yet except the Cli loop and the Domain types (`docs/domain-model.md`). The Angular UI is scaffolded as `NutriTrack.Web` (2026-11-27, starter app with a dev proxy that forwards `/v1` unchanged to the Api at `http://localhost:5156`); its design (screens) is still to do. The Azure Functions project is not scaffolded (it needs the Functions Core Tools).

- **Domain:** `Food`, `MealEntry`, `DailyLog` and their rules. No UI, no database types, no Azure SDK.
- **Infrastructure.\*:** one library per store, each implementing interfaces the Domain defines: `Postgres` (EF Core, food catalog, pgvector), `Cosmos` (meal logs, chat history), `Redis` (cache), `Messaging` (Service Bus).
- **Api and Cli:** thin; they call into Domain and never talk to a database directly. The Api is the composition root: it wires the Infrastructure implementations in.
- **Worker:** the Insights worker (Container Apps); consumes Service Bus messages through `Infrastructure.Messaging`.
- The interfaces live with the code that needs them. Swapping in-memory storage for PostgreSQL, and later for Cosmos, should not change the Domain.

## 6. Build order: infrastructure only when a component needs it

| Step | What exists after it | Infrastructure needed |
|---|---|---|
| 1. Domain types + JSON file (Weeks 1-2) | CLI with `Food`, `MealEntry`, `DailyLog`, saved to a file | none |
| 2. Meals API, in-memory (Weeks 3-4) | log a meal, get a daily total over HTTP | none |
| 3. PostgreSQL (Week 5) | data survives restarts; food catalog | PostgreSQL in Docker (local) |
| 4. Containerise the API (Week 6) | image of the API | Azure Container Registry, App Service |
| 5. Run in the cloud (Weeks 7-8) | API on Container Apps, then AKS | Container Apps environment, AKS (tear down after labs) |
| 6. Cosmos, vectors, Redis (Weeks 9-12) | meal logs in Cosmos, semantic search, cache | Cosmos DB, pgvector on Azure PostgreSQL, Redis |
| 7. Messaging and Functions (Week 13) | photo flow, events | Service Bus, Event Grid, Function App |
| 8. Secrets and observability (Week 14) | no secrets in config, end-to-end tracing | Key Vault, App Configuration, Application Insights |

Rule: a resource is created only in the step that first needs it, with a resource group per lab and a teardown at the end. Resources are defined as Bicep from step 4 onward.

## 7. Cross-cutting rules (proposed)

- **Secrets:** none in the repository, ever. Local: user secrets or environment variables. Azure: Key Vault via managed identity.
- **Image tags:** the convention in `docs/adr/20261120125349-acr-image-tagging-convention-for-nutritrack-cli.md` (repository `nutritrack-cli`, short Git SHA as the tag, `latest` only as a convenience pointer).
- **Cost (money is limited, so this is a rule):**
  - One budget alert on the subscription (it only alerts, it does not stop spending). Delete each lab's resource group when the lab ends.
  - **Develop locally first, use Azure only for short labs.** PostgreSQL in Docker; the official Service Bus emulator in Docker (it needs two containers, the emulator and SQL Server, and at least 2 GB RAM and 5 GB disk); Azurite for storage; the Cosmos DB emulator.
  - **Service Bus tiers:** Basic supports queues only. Topics and subscriptions need Standard, which has an hourly base charge billed once per month per subscription. I could not confirm the current amount: check the Azure pricing page before creating a Standard namespace.
  - **Cosmos DB free tier:** 1000 RU/s and 25 GB free for the life of the account, one free-tier account per subscription. It must be switched on when the account is created, not added later. Serverless accounts cannot use it.
  - Container Apps, AKS, Managed Redis and PostgreSQL on Azure bill while they exist: create them for a lab, then delete them.
- **Docs:** each decision gets one short ADR; Azure Boards holds the tasks.

## 8. NutriTrack in Life OS (proposed 2026-11-26)

NutriTrack is meant to become **one service of a larger product**, an AI-driven personal operating system ("Life OS") that connects long-term goals with daily tasks, meals, workouts and budget. Life OS itself is out of scope until after the AI-200 exam. This section only records what NutriTrack must do now so that it can later be one service among several.

Microservice boundaries belong **between** Life OS domains (goals, tasks and habits, meals, workouts, budget), not inside NutriTrack. So NutriTrack stays one clean service: a modular monolith plus its worker and Functions (section 4), not a set of smaller services. Agreed in chat on 2026-11-26; to be recorded as an ADR.

```mermaid
flowchart LR
    User([User]) --> GW[Future gateway / client]
    GW --> Goals[Goals service<br/>future]
    GW --> NT[NutriTrack service<br/>this project]
    GW --> Work[Workouts service<br/>future]
    GW --> Budget[Budget service<br/>future]
    Goals -- CalorieTargetSet --> NT
    NT -- MealLogged, DailyGoalReached --> Bus[[Event bus]]
    Bus --> Budget
    Bus --> Goals
```

The other services in the diagram are illustrative. None is designed.

### Rules for NutriTrack from now on
1. **Own data.** NutriTrack's databases (PostgreSQL, Cosmos DB, Redis) are used only by NutriTrack. Other services get data through its API or its events, never by reading its stores.
2. **Identity comes from outside.** The service reads the user ID from a token (JWT now, Entra ID later). It does not store users or passwords. Every record carries `userId`.
3. **A versioned API.** Routes start with `/v1/`, documented with OpenAPI. This is the first contract.
4. **Events are the second contract.** NutriTrack publishes `MealLogged` and `DailyGoalReached`. It may consume `CalorieTargetSet` from a future Goals service. Event names and payloads are written down and versioned, like the API.
5. **No code sharing between services.** Only contracts (API schemas, event schemas) are shared. No project reference into another service.
6. **Its own deployable unit.** Own image, own configuration, own deployment, as already planned for ACR and Container Apps.

### Expected integration points
- **Goals set the calorie target.** NutriTrack receives the target and does not calculate it.
- **The AI planner produces meal plans.** NutriTrack compares what was eaten with the plan.
- **Budget uses food data** (cost, ingredients) that NutriTrack may expose.

### Deliberately not built now
No API gateway, no shared auth service, no shared platform project, and no Life OS services. These are cheap to add once a second service exists, and expensive to guess before.

## 9. Decisions (answered 2026-11-26; ADRs still to write)

1. **Client: Angular UI, yes.** Project set up as `NutriTrack.Web` on 2026-11-27 (Angular 22, TypeScript, SCSS, routing, no SSR). It still needs a design (screens). The UI is built with AI help and is not a learning focus. The roadmap and the 12.5 h plan have no UI time, so it must be scheduled or placed after the exam. The Blazor project on the story 9 branch is not used.
2. **The story 9 scaffold: drop.** Not merged. The branch `github/story/9-scaffold-net-solution-with-layered` (LiteDB, Blazor, generated code) is not used.
3. **Primary repo host: GitHub for now** (changed on 2026-11-26; Azure DevOps was chosen first, then reversed). Azure DevOps becomes the mirror, to be set up later. Azure Boards still holds the work items. `REPO-SETUP.md` is updated.
4. **Several projects instead of one `Infrastructure` project** (decided in principle). The split, for example one project per store (PostgreSQL, Cosmos DB, messaging), is revisited when the second store is added (plan Week 9).
5. **Photo flow: no design needed now.** It is out of scope. If the Week 13 Service Bus and Functions labs need a message, use another one (for example `MealLogged`) in place of the photo-analysis queue.
6. **Life OS repository layout:** ~~one repository per service, or one repository for all of Life OS?~~ **Decided 2026-11-26: NutriTrack stays in its own repository for now. The Life OS layout is revisited when a second service starts.** If that layout is multi-repo, shared contracts (API and event schemas) go in their own small repository. Services share contracts only, never code (rule 5, section 8).
7. **Event format: plain JSON messages on Service Bus**, chosen so the project exercises Azure Service Bus (an AI-200 topic). Develop against the local emulator; see the cost rule in section 7 before creating a Standard namespace on Azure. CloudEvents is not used for now.
