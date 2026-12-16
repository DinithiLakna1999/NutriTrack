# Design note: the /v1 SPA-to-API contract and the CI test gate

Story 63. The decision itself, with its alternatives, is recorded in
[ADR 20261215141130 v1-route-prefix-and-spa-proxy-alignment](adr/20261215141130-v1-route-prefix-and-spa-proxy-alignment.md); the test-hosting
dependency in [ADR 20261215140715 api-contract-tests-use-webapplicationfactory](adr/20261215140715-api-contract-tests-use-webapplicationfactory.md).
This note explains the reasoning for a returning learner and holds the evidence.

## Why /v1/ is non-negotiable

- **It is a project constraint, not a preference.** `docs/ARCHITECTURE.md` lists "a versioned API,
  routes start with `/v1/`" as the first contract, and `docs/TECH-STACK.md` and `README.md` repeat it.
- **It makes the next version cheap.** A breaking change can ship as `/v2` next to `/v1`, and the
  SPA moves when it is ready. Without a prefix there is nowhere to put the second version.
- **It keeps reverse-proxy rules trivial.** One rule ("forward `/v1` as is") works in the Angular dev
  server today and in Container Apps ingress or a gateway later. `/healthz` stays unprefixed because
  probes should not depend on an API version; it is reserved for Story #15 and does not exist yet.

## Why the proxy moved, not the API

The API owns its surface; the SPA is the flexible client. Changing the client is one file
(`NutriTrack.Web/proxy.conf.json`) and no rewrite. Rewriting `/api` to `/v1` instead would hide
drift: the SPA and the API would disagree about every path and nothing would fail. Each setting in
the proxy file is explained in `NutriTrack.Web/README.md`, section "Dev proxy".

### 5156, not 5000

The story's example uses `http://localhost:5000`, which is Kestrel's default when no launch profile
is used. This project's `http` launch profile (`NutriTrack.Api/Properties/launchSettings.json`) is
`http://localhost:5156`, and the story also says to stay consistent with that file, so the proxy
targets 5156 and a test keeps the two in step.

## How the contract is checked

| What | Where | Runs in |
|---|---|---|
| `GET /v1/ping` is 200, `application/json`, exactly `{"status":"ok","version":"v1"}`; `/ping`, `/`, `/api/ping`, `/api/v1/ping` are 404; every route is under `/v1` or is `/healthz` | `NutriTrack.Tests/Api/V1ContractTests.cs` | `build-and-test` |
| One `MapGroup("/v1")` in `Program.cs`; proxy target equals the `http` launch profile; the CI gate settings | `NutriTrack.Tests/Architecture/SpaApiContractConfigTests.cs` | `build-and-test` |
| The SPA requests the relative `/v1/ping` | `NutriTrack.Web/src/app/api-health.service.spec.ts` | `build-web` |
| One `/v1` proxy context, no `pathRewrite`, target 5156 | `NutriTrack.Web/src/app/proxy-config.spec.ts` | `build-web` |

None of these exercises the real dev-server proxy, because that needs both servers running; the
manual check below does.

### Manual proxy check

```bash
dotnet run --project NutriTrack.Api --launch-profile http   # repository root
npm start                                                   # NutriTrack.Web, second terminal
curl -i http://localhost:4200/v1/ping
```

## The CI test gate

ADR `20261210071631-domain-tests-run-without-fail-fast-and-report-coverage-without-a-gate` already
gave `build-and-test` the TRX logger, coverage, the `test-results` artifact (`if: always()`) and
`stopOnFail: false`. Story 63 added, in `.github/workflows/ci.yml` (`build-and-test` only):

- `strategy.fail-fast: false`, so a future matrix never cancels sibling legs.
- A `shell: bash` Test step with `pipefail` that captures the exit code of `dotnet test NutriTrack.slnx`
  (`|| status=$?`), prints an `::error` annotation and ends with `exit "$status"`: the whole
  suite runs, then one verdict.
- The console logger at normal verbosity, so the log names each failing test.

What would defeat it: `continue-on-error`, `|| true`, a `--filter`, `fail-fast: true`, or dropping
the `exit "$status"`. `SpaApiContractConfigTests.CiWorkflow_BuildAndTestJob_CannotMaskTestFailures`
fails on each of those.

## Evidence

### Manual proxy check

Run on 2026-12-15 against the working tree committed as `67ee98a` (Web changes) on top of
`c0967f0` (headers abridged):

```text
$ curl -si http://localhost:4200/v1/ping
HTTP/1.1 200 OK
content-type: application/json; charset=utf-8
server: Kestrel

{"status":"ok","version":"v1"}

$ curl -s -o /dev/null -w "%{http_code} %{content_type}\n" http://localhost:4200/api/ping
200 text/html          # not proxied any more: the dev server's index.html fallback
$ curl -s -o /dev/null -w "%{http_code}\n" http://localhost:5156/ping
404
```

### CI gate goes red (local reproduction)

On 2026-12-15, in a throwaway git worktree at commit `50ff291` (removed afterwards; nothing from
it was committed), `NutriTrack.Tests/CiGateProofTests.cs` added
`CiGate_DeliberateFailure_FailsTheRun() => Assert.Fail("intentional CI gate proof")`. The CI commands
were run as written in `ci.yml`: `dotnet restore NutriTrack.slnx`, `dotnet build NutriTrack.slnx
--no-restore --configuration Release`, then the Test step's script under `bash -eo pipefail` (how
GitHub runs `shell: bash`).

```text
EXIT=1
  Failed NutriTrack.Tests.CiGateProofTests.CiGate_DeliberateFailure_FailsTheRun [5 ms]
  Error Message:
   intentional CI gate proof
Total tests: 206
     Passed: 205
     Failed: 1
::error title=Tests failed::dotnet test exited with 1; failing tests are listed above and in the test-results artifact
TRX (excerpt): <ResultSummary outcome="Failed">  <Counters total="206" executed="206" passed="205" failed="1" ...>
```

The step exits non-zero, names the failing test, and every other test still ran (206 executed).

### GitHub run evidence: pending (owner action)

This could not be produced by the run that wrote this note, because it cannot push. To complete it:

1. Branch `chore/prove-ci-gate` from `main` (after this story merges).
2. Add the `CiGate_DeliberateFailure_FailsTheRun` test above, push, and open a draft PR.
3. Paste the red `build-and-test` run URL here: _pending_.
4. Close the PR unmerged, delete the branch, and confirm `main` is still green.
