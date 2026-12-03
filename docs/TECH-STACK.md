# NutriTrack tech stack and coding guidelines

Backup of the values stored in the Brunelly project **NutriTrack** (local dev env `dinithi-dev`), read from the project edit page on **2026-11-29**, taken before finishing the "Continue your AI project setup?" step on Settings > Projects. That step replaces the project's existing details.

To restore: Brunelly > project NutriTrack > edit page > Project Context & Goals > Edit, and Tech Stack > Edit, and paste the text below.

Status: this is a point-in-time copy, not a decision record. Architecture decisions live in [ARCHITECTURE.md](ARCHITECTURE.md) and `docs/adr/`.

## Project description (as stored)

See [PROJECT-OVERVIEW.md](PROJECT-OVERVIEW.md). The stored text is the same three paragraphs. App types stored: Web App, Mobile Web, API.

## Tech stack (as stored)

| Section | Choices |
|---|---|
| Frontend | Angular, TypeScript, SCSS |
| Backend | ASP.NET Core |
| Database | PostgreSQL, Redis, Azure Cosmos DB for NoSQL, Azure Managed Redis |
| CI/CD pipeline | GitHub Actions |
| Hosting and infrastructure | Azure |

Not in the stored stack, but part of the plan (see ARCHITECTURE.md): a Python AI service and Azure Functions in Python (pending the hybrid-stack decision), Azure Service Bus, Event Grid, Key Vault, App Configuration, OpenTelemetry with Application Insights.

## Coding guidelines (as stored, 8 items)

1. **Azure SDKs directly:** use the official Azure SDKs (.NET, and Python for the AI service and Functions) to talk to Cosmos DB, PostgreSQL, Redis, Service Bus, Event Grid and Key Vault, with no wrapper that hides them. Exam skills depend on knowing how the SDK calls work.
2. **Every feature maps to an AI-200 skill:** each piece of work links to a skill from the study guide (for example "Cosmos DB change feed" or "Service Bus dead-letter handling"). The skills tracker records the commit that proves it.
3. **Config and secrets the Azure way:** settings in App Configuration, secrets in Key Vault, nothing in code or git. Local values stay in a git-ignored `.env`.
4. **Observable by default:** add OpenTelemetry tracing and structured logs as services are built, so the logs and KQL queries the exam covers are practiced on real data.
5. **C#:** nullable reference types on, `.editorconfig` formatting, small classes, domain logic in `Domain` and nothing database-related there.
6. **TypeScript:** strict mode for Angular.
7. **Python:** type hints, formatted and linted with Ruff (proposed), and mostly SDK calls, not frameworks.
8. **Tests:** xUnit tests for Domain logic first. No coverage number is enforced yet.

## Drafted earlier but not stored in Brunelly

**Weekly habit** (the ninth guideline in the earlier draft): debug one deliberately broken implementation, add one production-quality improvement, and delete any Azure lab resources when the lab ends.

**General constraints** (the Brunelly tech stack card did not show a constraints section, so these may not be stored):
- NutriTrack owns its data: every record carries a user ID and is partitioned by it. Other services use only its API and events.
- Versioned REST API (`/v1/`) with OpenAPI documentation.
- TLS for all traffic, Azure's default encryption at rest, and no secrets in the repository: Key Vault with managed identity in Azure, a git-ignored `.env` locally.
- Cost control: a budget alert, local emulators first, and each lab's Azure resources deleted when the lab ends.

## Not captured

- Anything on the project page that was not visible: key goals (none were shown), risks and assumptions (empty), user roles (one role, "user"), documents (none).
- The content of the generated result waiting behind the Continue banner. It could not be read before it is opened in the UI.
