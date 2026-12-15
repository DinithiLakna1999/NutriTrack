# NutritrackWeb

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 22.3.0.

## Development server

To start a local development server, run:

```bash
ng serve
```

Once the server is running, open your browser and navigate to `http://localhost:4200/`. The application will automatically reload whenever you modify any of the source files.

## Dev proxy

`ng serve` (`npm start`) proxies every request under `/v1` to the API, configured in `proxy.conf.json` and wired through `angular.json` (`serve.options.proxyConfig`). The app calls relative URLs such as `/v1/ping` (`src/app/api-health.service.ts`), so the same code works behind any reverse proxy later.

Why each setting is there (the full reasoning is in `docs/v1-spa-api-contract-design-note.md` at the repository root):

- **One context, `/v1`, and no `pathRewrite`.** The API owns the `/v1` prefix (`NutriTrack.Api/Program.cs` maps every business route under `MapGroup("/v1")`). A rewrite would let the SPA and the API disagree about paths without anything failing, and every future proxy would have to copy it. The old `/api` context was removed rather than rewritten, so there is exactly one contract.
- **Why the proxy moved and not the API.** `/v1/` is a project constraint (`docs/ARCHITECTURE.md`, `docs/TECH-STACK.md`); the SPA is the flexible client, so it follows the API.
- **`target: http://localhost:5156`.** This is the `http` launch profile in `NutriTrack.Api/Properties/launchSettings.json`. Plain HTTP avoids dev-certificate trust problems in the proxy. (Kestrel's bare default port is 5000, which some examples use; this project's launch profile is 5156, and the proxy must match it.)
- **`secure: false`.** Do not verify a TLS certificate on the target. It changes nothing for an `http` target, but keeps the proxy working if someone points it at the `https` profile (`https://localhost:7257`) with an untrusted dev certificate.
- **`changeOrigin: true`.** Rewrites the `Host` header to the target (`localhost:5156`) so the API sees a request addressed to itself, not to `localhost:4200`.

`src/app/proxy-config.spec.ts` fails if `/api` or a `pathRewrite` comes back or the target moves; `NutriTrack.Tests/Architecture/SpaApiContractConfigTests.cs` fails if the target drifts from the launch profile.

Manual check (needs both servers, so it is not part of `npm test`):

```bash
dotnet run --project NutriTrack.Api --launch-profile http   # from the repository root
npm start                                                   # from NutriTrack.Web, in a second terminal
curl -i http://localhost:4200/v1/ping                       # expect 200 and {"status":"ok","version":"v1"}
```

## Code scaffolding

Angular CLI includes powerful code scaffolding tools. To generate a new component, run:

```bash
ng generate component component-name
```

For a complete list of available schematics (such as `components`, `directives`, or `pipes`), run:

```bash
ng generate --help
```

## Building

To build the project run:

```bash
ng build
```

This will compile your project and store the build artifacts in the `dist/` directory. By default, the production build optimizes your application for performance and speed.

## Running unit tests

To execute unit tests with the [Vitest](https://vitest.dev/) test runner, use the following command:

```bash
ng test
```

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
