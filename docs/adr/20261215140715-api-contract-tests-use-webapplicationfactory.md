# API contract tests use WebApplicationFactory

## Status
Accepted

## Context
Story 63 AC1 asks that `GET /v1/ping` returns 200 with `application/json`, that `GET /ping`
returns 404, and that "the registered endpoint list" shows every business route under the single
`/v1` group. Until now `NutriTrack.Tests` referenced only `NutriTrack.Domain` and had no way to host
the API. ADR-P6 (`20261210071631-domain-tests-run-without-fail-fast-and-report-coverage-without-a-gate`)
declined new dependencies (a ReportGenerator action, a dotnet local-tool manifest) for reporting the
story did not need. ADR-P7
(`20261215122123-module-reference-boundaries-are-enforced-by-a-directory-build-targets-guard`)
exempts `NutriTrack.Tests` from the module reference rules.

## Decision
`NutriTrack.Tests` references `NutriTrack.Api` and the `Microsoft.AspNetCore.Mvc.Testing` package
(10.0.x, matching the pinned .NET 10 SDK), and `NutriTrack.Tests/Api/V1ContractTests.cs` hosts the
API in memory with `WebApplicationFactory<Program>`, reading routes from `EndpointDataSource`.

This is a narrow, deliberate override of ADR-P6's stance on new tooling dependencies: ADR-P6 declined
packages for a report the story did not gate on, whereas AC1's status, content-type and
endpoint-list checks cannot be made without hosting the API, and in-memory hosting is the
framework's own test host for exactly that.

## Alternatives
- **Start the API as a child process (`dotnet run`) and call it over HTTP.** Rejected: slow, needs a
  fixed free port on every machine and CI runner, and cannot read `EndpointDataSource`, so the
  "single /v1 group" half of AC1 could not be checked.
- **Only check `Program.cs` as text.** Kept as an extra guard (`SpaApiContractConfigTests`), but on
  its own it proves nothing about status codes or content types.

## Consequences
- AC1 is asserted on every `dotnet test`, locally and in the `build-and-test` CI job, with no running
  server and no port.
- The test assembly now pulls in the Api and, transitively, the four `Infrastructure.*` libraries;
  this is allowed by ADR-P7's `NutriTrack.Tests` exemption and the boundary guard still passes.
- When the Api gains real services (databases, Key Vault), the factory will need test overrides
  (`WithWebHostBuilder`) so contract tests stay free of external I/O.
- The package version is pinned and must be bumped with the SDK band.
