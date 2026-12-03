# NutriTrack: Project Overview

Status: **draft, 2026-11-29.** This describes the target product. Today the repository holds a console prototype, empty project scaffolds and an Angular starter app. See [ARCHITECTURE.md](ARCHITECTURE.md) for what is built and in which order.

## Summary

**NutriTrack** is an AI-assisted nutrition tracking service that turns everyday food logging into personalised, goal-aware guidance. People trying to eat well often struggle with tedious meal logging, scattered nutrition data, and advice that ignores their own habits and goals. NutriTrack addresses this by letting users log meals by typing, and later by photo, tracking daily calories and macros against a personal target, and answering questions from their own meal history.

The service is built for individuals who want to eat better: busy professionals, students and self-improvement enthusiasts. It is designed as the nutrition service of a larger personal operating system ("Life OS"), where goals, tasks, workouts and budget connect. An AI coach uses semantic food search and retrieval-augmented generation over the user's own data to give relevant answers. Users interact through a responsive Angular web app, backed by an ASP.NET Core API, a Python AI service, PostgreSQL with pgvector, Azure Cosmos DB, Redis, Azure Service Bus, Event Grid and Azure Functions, all deployed as containers on Azure.

To fit within a wider ecosystem, NutriTrack exposes a versioned API and communicates through events: it publishes `MealLogged` and `DailyGoalReached` and consumes targets such as `CalorieTargetSet` from other services. It owns its data, partitions every record by user, keeps secrets in Azure Key Vault, and is instrumented with OpenTelemetry for end-to-end tracing and troubleshooting. Privacy-conscious design (data minimisation, per-user data isolation, deletion on request) is a design goal from the start.

## Notes on this text

- It assumes the hybrid stack: C# for the core (Api, Domain, Worker), Python for the AI and vector service and for Azure Functions. If the stack stays C# only, replace "a Python AI service" in the second paragraph.
- It makes no compliance claims (SOC 2, GDPR certification, SAML). No compliance work has been done.
- It is a single-user-focused service. Multi-tenancy and enterprise identity are not goals.
- The photo-logging feature is out of scope for now (see decision 5 in `ARCHITECTURE.md`).
