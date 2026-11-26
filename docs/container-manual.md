# Container Image Management: Manual Build, Tag, and Push to ACR

Manual procedure for building the `NutriTrack.Cli` container image and pushing it to an Azure
Container Registry (ACR). No CI/CD automation is used here by design; see
[AZURE-DEVOPS.md](AZURE-DEVOPS.md) for the project's manual-first approach to infrastructure.

Last updated: 2026-11-20

## Prerequisites

- Docker installed and the daemon running, verified with:

      docker info

- Azure CLI installed and signed in. Sign-in itself (tenant, MFA) is already covered in
  [AZURE-DEVOPS.md](AZURE-DEVOPS.md#1-azure-cli-access); this document assumes that step is done.
- An ACR instance that already exists, plus its login server. Provisioning the ACR instance
  itself is out of scope for this document — the story assumes it exists. Look up the login
  server with:

      az acr show --name <acrName> --resource-group <resourceGroup> --query loginServer -o tsv

- The signed-in identity has the `AcrPush` role (or higher) on that registry.

## Naming and tagging convention

Full decision and rationale: [ADR: ACR image tagging convention for
NutriTrack.Cli](adr/20261120125349-acr-image-tagging-convention-for-nutritrack-cli.md). In short:

- Repository name: `nutritrack-cli` (lowercase, hyphenated — ACR repository names cannot use the
  PascalCase project name `NutriTrack.Cli`).
- Primary tag: the short Git commit SHA (`git rev-parse --short HEAD`), so every pushed image is
  traceable to the commit it was built from.
- `latest`: pushed alongside the SHA tag as a mutable convenience pointer only. Never rely on
  `latest` for a reproducible deploy.
- Full reference shape: `<acrName>.azurecr.io/nutritrack-cli:<tag>`.

**Never commit a real ACR name, subscription ID, or token to this file or the repository.**
Everywhere below, `<acrName>` and `<resourceGroup>` are placeholders — substitute your own values
locally, and do not paste them back into tracked files.

## Procedure

Run every command from the **repository root**, not from `NutriTrack.Cli/`. The Dockerfile's
`COPY NutriTrack.Cli/...` and `COPY NutriTrack.Domain/...` instructions (see [ADR: Multi-stage
Dockerfile for NutriTrack.Cli](adr/20261120122719-multi-stage-dockerfile-for-nutritrack-cli.md))
are relative to the repository root, so building from inside a project subdirectory fails with a
missing-source error.

### 1. Determine the tag

    TAG=$(git rev-parse --short HEAD)

### 2. Build the image

    docker build -t nutritrack-cli:$TAG .

### 3. Tag the image for ACR

    docker tag nutritrack-cli:$TAG <acrName>.azurecr.io/nutritrack-cli:$TAG
    docker tag nutritrack-cli:$TAG <acrName>.azurecr.io/nutritrack-cli:latest

### 4. Sign in to the registry

    az acr login --name <acrName>

This delegates to the already-authenticated Azure CLI session rather than using the ACR admin
account, so no long-lived shared credential needs to be managed (see the ADR for the full
reasoning).

### 5. Push the image

    docker push <acrName>.azurecr.io/nutritrack-cli:$TAG
    docker push <acrName>.azurecr.io/nutritrack-cli:latest

### 6. Verify

    az acr repository show-tags --name <acrName> --repository nutritrack-cli --output table

Confirm both the SHA tag and `latest` appear in the output.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `unauthorized: authentication required` on push | The `az acr login` session expired | Rerun `az acr login --name <acrName>` |
| `repository name must be lowercase` | The tag string contains uppercase characters (for example, pasting `NutriTrack-Cli`) | Use the exact lowercase repository name `nutritrack-cli` |
| `COPY failed: file not found` / missing `NutriTrack.Domain/...` during build | `docker build` was run from inside `NutriTrack.Cli/` instead of the repository root | Re-run the build from the repository root, as shown above |
| Image runs correctly on an Apple Silicon (arm64) workstation but fails to pull or run elsewhere | Docker built an arm64 image by default; the base images in the Dockerfile target Linux/amd64 | Add `--platform linux/amd64` to the `docker build` command |

## Related documents

- [REPO-SETUP.md](REPO-SETUP.md): repository and remote setup.
- [AZURE-DEVOPS.md](AZURE-DEVOPS.md): Azure CLI access and sign-in.
- [ADR: Multi-stage Dockerfile for NutriTrack.Cli](adr/20261120122719-multi-stage-dockerfile-for-nutritrack-cli.md)
- [ADR: ACR image tagging convention for NutriTrack.Cli](adr/20261120125349-acr-image-tagging-convention-for-nutritrack-cli.md)
