# Zero-cost tooling rationale

- Status: Accepted
- Date: 2026-11-04

## Context

NutriTrack is a learning-focused capstone. Version 1 needs a complete, reproducible .NET stack without recurring infrastructure spend, and the repository must remain usable on a developer laptop and in a free CI tier. The project description mentions both Angular and Blazor, while the story decisions consistently choose Blazor WebAssembly.

## Decision

Version 1 uses .NET 10, Blazor WebAssembly, LiteDB 5.0.21 behind the `IRepository<TEntity>` port, Swashbuckle 10.3.1 for OpenAPI, and open-source or free-tier tooling only. EF Core with PostgreSQL, Redis, and Azure OpenAI are deferred until a later story needs them. LiteDB is treated as a single-process V1 database, and the repository abstraction is the migration seam for a future EF Core implementation. The Angular entry in the tech-stack documentation is a documentation error; Blazor WebAssembly is authoritative.

## Consequences

- V1 has no database server, cache, or paid AI service to provision.
- LiteDB is not a multi-process production database; scaling out requires the planned EF Core/PostgreSQL migration.
- The generic repository is transitional. Downstream features should add aggregate-specific interfaces instead of widening the generic contract.
- Blazor WebAssembly runs in the browser, so server-side secrets and privileged operations must remain in the API.
- Swagger UI and the OpenAPI document are enabled unconditionally in this scaffold; environment-based production gating is a follow-up.
- EF Core/PostgreSQL, Redis, Azure OpenAI, persistence integration tests, and browser automation are not implemented by this story.
