# ACR image tagging convention for NutriTrack.Cli

## Status
Accepted

## Context
Story 4 requires a manual, reproducible workflow for pushing the `NutriTrack.Cli` image (see
`20261120122719-multi-stage-dockerfile-for-nutritrack-cli.md`) to an Azure Container Registry
(ACR), with the story's technical constraints stating the tagging convention must be explicit and
that only manual steps are in scope (no CI/CD). The repository owner needs a single, unambiguous
naming/tagging scheme to follow by hand, and a sign-in method that does not require keeping a
long-lived credential in or near the repository.

## Decision
- **Repository name:** `nutritrack-cli` (lowercase, hyphenated). This deliberately differs from
  the PascalCase project/csproj name `NutriTrack.Cli` — ACR and Docker repository names must be
  lowercase, so the difference is a platform requirement, not a typo.
- **Primary tag:** the short Git commit SHA, obtained with `git rev-parse --short HEAD`, so each
  pushed image is traceable back to the exact source commit it was built from.
- **`latest` tag:** pushed alongside the SHA tag purely as a mutable convenience pointer to "the
  most recently pushed image". It is explicitly **not** to be relied on for reproducible deploys,
  since it can be overwritten by a later push and drifts if images are pushed out of order.
- **Full image reference shape:** `<acrName>.azurecr.io/nutritrack-cli:<tag>`, matching the
  story's validated assumption of the standard `acrname.azurecr.io/image:tag` format.
- **Authentication:** `az acr login --name <acrName>`, which delegates to the already-authenticated
  Azure CLI / Entra ID session (see `AZURE-DEVOPS.md`), rather than enabling the ACR admin account
  and using `docker login -u/-p`. The admin account issues a long-lived shared credential that
  would have to be kept out of docs/source control — directly conflicting with this project's
  "keep secrets out of source control" guideline — whereas `az acr login` reuses an identity that
  is already managed outside the repository.

## Consequences
- SHA tags accumulate in the registry with no retention or cleanup policy yet; this is acceptable
  for a learning project with low image volume, but should be revisited once a real
  deployment/CI story introduces automated builds that push more frequently.
- `latest` is mutable and can point to an older image than the most recent SHA tag if pushes
  happen out of order (for example, from two different machines). Anyone consuming `latest` for
  anything beyond a quick manual check should pin to a SHA tag instead.
- No digest pinning is used yet. Revisit this decision if/when a real deployment or CI/CD story
  needs guaranteed byte-for-byte reproducibility beyond what a SHA tag provides.
