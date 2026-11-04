# Azure DevOps: CLI Access and Work Tracking

Reference for using Azure Boards and Azure Repos from the command line, and for how work is tracked. The repository setup itself is in [REPO-SETUP.md](REPO-SETUP.md).

Last updated: 2026-11-04

## Scope

Azure DevOps (Boards, Repos, pull requests) does not require an Azure subscription. A subscription is only needed later for Azure resources (containers, databases, and so on) and for optional paid Azure DevOps extras. The Azure CLI lists subscriptions on sign-in because it signs in to both services.

| Item | Value |
|---|---|
| Organization | `nutritrack-labs` |
| Project | `NutriTrack` (private, Git, Agile process) |
| Repository | `NutriTrack` (default branch `main`) |

## 1. Azure CLI access

Prerequisites: Azure CLI with the `azure-devops` extension.

**Set defaults** (local setting only):

    az devops configure --defaults organization=https://dev.azure.com/nutritrack-labs project=NutriTrack

**Option A: sign in with Microsoft (preferred).**

    az login --tenant <tenant-id> --allow-no-subscriptions

- The tenant requires multi-factor authentication. A plain `az login` fails with `AADSTS50076`; passing the tenant ID prompts for the MFA step.
- `--allow-no-subscriptions` lets the sign-in succeed whether or not the account has a subscription.
- At the subscription selection prompt, press Enter to keep the default.

**Option B: personal access token (PAT).** Use this if Option A cannot be completed.

1. In Azure DevOps: **User settings > Personal access tokens > New Token**.
2. Organization `nutritrack-labs`, short expiry (for example 30 days), custom scopes **Work Items (Read & write)** and **Code (Read)** only.
3. Run `az devops login --organization https://dev.azure.com/nutritrack-labs` and paste the token at the hidden prompt.
4. Revoke the token under the same page when it is no longer needed.

Never store a token in the repository, in documentation or in chat.

**Verify:**

    az repos list --output table

## 2. Common commands

Read:

    az boards work-item show --id <id>
    az boards query --wiql "SELECT [System.Id],[System.Title],[System.State] FROM WorkItems WHERE [System.TeamProject] = 'NutriTrack'" --output table
    az repos pr list --status active --output table
    az repos pr show --id <id>

Write (confirm before running):

    az boards work-item create --type "Task" --title "<title>"
    az boards work-item update --id <id> --state "Active"
    az repos pr create --source-branch <branch> --target-branch main --title "<title>"

Help for any command: add `--help`, for example `az boards work-item create --help`.

## 3. Work tracking

Work is tracked in Azure Boards in two tracks, each one an Epic:

| Track | Epic | Scope |
|---|---|---|
| Platform and architecture | #3 NutriTrack platform and architecture | Repository and tooling, architecture decisions, environments, infrastructure as code, pipelines, security |
| AI-200 learning plan | #12 AI-200 12-week plan | One Feature per week, weekly rules, skills tracker, practice questions |

All items use the project's default area (`NutriTrack`), so they appear on the team backlog and board without extra team settings.

- Hierarchy: Epic > Feature > User Story (Task items can be added under a User Story).
- Created 2026-10-16: Epic #3 (3 Features, 20 User Stories) and Epic #12 (12 weekly Features, 10 User Stories under Week 1). Completed items are in state `Closed` (the Agile process has no `Done` state).
- Weeks 2 to 12 contain the Feature only; their User Stories are added as each week approaches.
- Learning items that produce product work are linked to the related Platform item.
- Architecture decisions use two locations. The story-mandated `0001-zero-cost-tooling-rationale.md` keeps its sequential name under `docs/architecture/`. All new records use `docs/adr/YYYYMMDDHHMMSS-kebab-title.md` with the UTC write time and a kebab-case title. Cite a new record by its full filename, including the identifier and slug, never by a bare number. Boards holds the tasks; the repository holds the reasoning.
- Commits link to work items by mentioning the ID (`#12`) in the commit message when the code is in Azure Repos.
