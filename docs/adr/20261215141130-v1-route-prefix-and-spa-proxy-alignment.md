# Business routes live under one /v1 group and the dev proxy forwards /v1 unchanged

## Status
Accepted

## Context
Before Story 63, `NutriTrack.Web/proxy.conf.json` forwarded `/api` to `http://localhost:5156`,
while `NutriTrack.Api/Program.cs` served only the template `GET /`. The SPA therefore had no route
it could reach. Routes starting with `/v1/` are a stated project constraint
(`docs/ARCHITECTURE.md`, "A versioned API. Routes start with `/v1/`"; `docs/TECH-STACK.md`;
`README.md`; and Story 63's technical constraints, which also forbid path rewriting anywhere between
SPA and API). `/healthz` is reserved for Story #15 as the one documented exception; it does not
exist in the code yet.

Story 63 gives `http://localhost:5000` as the example proxy target, but also says to "keep the proxy
target consistent with launchSettings.json". The `http` profile in
`NutriTrack.Api/Properties/launchSettings.json` is `http://localhost:5156`, which `README.md` and
`CLAUDE.md` also document.

## Decision
Every business route is registered under the single `app.MapGroup("/v1")` in
`NutriTrack.Api/Program.cs` (first route: `GET /v1/ping`), and `/healthz` is the only sanctioned
route outside it. The Angular dev proxy has exactly one context, `/v1`, with no `pathRewrite`,
targeting `http://localhost:5156`: the client moved to the API's contract, not the other way round.

This deliberately overrides the story's `:5000` example in favour of its own
"consistent with launchSettings.json" constraint; the API's ports are not changed.

## Alternatives
- **Keep `/api` in the SPA and rewrite `/api` to `/v1` in the proxy.** Rejected: the SPA and API
  would disagree about paths without anything failing, and every future proxy (Container Apps
  ingress, a gateway) would have to copy the rewrite. The story forbids rewriting.
- **Move the API to `/api`.** Rejected: breaks the `/v1/` project constraint and leaves no room for
  a `/v2` alongside `/v1`.
- **Mount both `/api` and `/v1` on the API.** Rejected: two contracts to test and document, and the
  divergence this story removes would stay possible.
- **Target, or re-port the API to, `:5000`.** Rejected: diverges from `launchSettings.json`,
  `README.md` and `CLAUDE.md`; port 5000 is also taken by the AirPlay receiver on recent macOS.

## Consequences
- The SPA calls relative `/v1/...` URLs (`NutriTrack.Web/src/app/api-health.service.ts`); any
  deployment proxy must forward `/v1` unchanged.
- A new endpoint must join the `v1` group: `NutriTrack.Tests/Api/V1ContractTests.cs` fails on a route
  outside `/v1` other than `/healthz`, and
  `NutriTrack.Tests/Architecture/SpaApiContractConfigTests.cs` fails on a second `MapGroup` or a proxy
  target that drifts from the `http` launch profile. `NutriTrack.Web/src/app/proxy-config.spec.ts`
  fails if `/api` or a `pathRewrite` returns.
- When Story #15 adds `/healthz`, it is already allowlisted; nothing else is.
- Evidence that the CI gate goes red on a failing test, and the manual proxy check, are in
  `docs/v1-spa-api-contract-design-note.md` (section "Evidence"). The GitHub red-run link is pending
  owner action, as recorded there.
- Hosting the API in tests needed a new test dependency, recorded separately in
  `20261215140715-api-contract-tests-use-webapplicationfactory`.
