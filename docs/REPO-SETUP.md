# Repository Setup

Procedure for the NutriTrack source repository: one local Git repository mirrored to GitHub and Azure DevOps. This document is updated as the setup changes.

Last updated: 2026-11-26

## Overview

| Item | Value |
|---|---|
| Local path | `C:\Users\dinithi\Dinithi\NutriTrack` |
| Default branch | `main` |
| GitHub remote (`github`) | `https://github.com/DinithiLakna1999/NutriTrack.git` |
| Azure DevOps remote (`azure`) | `https://nutritrack-labs@dev.azure.com/nutritrack-labs/NutriTrack/_git/NutriTrack` |

## Status

| Step | State |
|---|---|
| Local repository created | Done |
| `CLAUDE.md` committed | Done |
| Empty GitHub repository created | Done |
| Empty Azure DevOps repository created | Done |
| Remotes `github` and `azure` configured | Done |
| Local branch renamed to `main` | Done |
| Azure CLI signed in to Azure DevOps (see [AZURE-DEVOPS.md](AZURE-DEVOPS.md)) | Done |
| Initial push to GitHub | Done |
| Initial push to Azure DevOps | Done |
| Primary host for pull requests chosen | Done: GitHub (2026-11-26; Azure DevOps was chosen earlier the same day, then reversed) |
| Azure Boards work items created (two Epics: platform and learning) | Done (2026-10-16) |
| Mirroring GitHub to Azure DevOps | Pending: to be set up later. Until then the Azure DevOps `main` is a snapshot (identical to GitHub at `62e520a` on 2026-11-26) and goes stale after each GitHub merge. |
| Mirroring between hosts automated | Pending |

## 1. Create the local repository

In Visual Studio: **Git > Create Git Repository > Local**.

- Local path: `C:\Users\dinithi\Dinithi\NutriTrack`
- `.gitignore` template: Default (VisualStudio)
- License template: None; do not add a README.

Use the **Local** option. The GitHub and Azure DevOps options publish the code to a remote as part of creation.

## 2. Create the empty remote repositories

Both remote repositories must be empty (no README, `.gitignore` or license), so that the initial push does not conflict with the local history.

**GitHub**

1. Create a new repository named `NutriTrack`, visibility **Private**.
2. Leave the README, `.gitignore` and license options unselected.

**Azure DevOps**

1. Open the organization at `dev.azure.com`.
2. Create a project named `NutriTrack` (visibility **Private**, version control **Git**).
3. The project creates an empty `NutriTrack` repository. Do not select **Initialize** on the empty repository page.
4. Copy the repository's HTTPS clone URL from **Repos > Clone**.

## 3. Configure the remotes

Remote names identify the host: `github` for GitHub and `azure` for Azure DevOps.

    git remote add github https://github.com/DinithiLakna1999/NutriTrack.git
    git remote add azure https://nutritrack-labs@dev.azure.com/nutritrack-labs/NutriTrack/_git/NutriTrack

Verify:

    git remote -v

These commands change local configuration only. Nothing is sent to a remote until a push.

## 4. Branch name

The local branch is `main`, matching the default branch of both hosts. It was renamed before the initial push:

    git branch -M main

## 5. Initial push

The first push to each remote opens a Git Credential Manager sign-in. Sign in with the account that owns the repository. Do not store passwords or access tokens in the repository or in documentation.

    git push -u github main
    git push -u azure main

If the machine already has saved credentials for another GitHub account, GitHub can answer a push with `Repository not found`. Include the account name in the remote URL so the correct account is requested:

    git remote set-url github https://DinithiLakna1999@github.com/DinithiLakna1999/NutriTrack.git

## 6. Keeping both remotes in sync

The two remotes are independent: a push to one host does not update the other, and a pull request exists only on the host where it was raised.

After each commit, push to both remotes:

    git push github
    git push azure

A plain `git push` (no remote name) sends the branch to its upstream only. The upstream is whichever remote was last pushed with `-u`; check it with `git branch -vv`.

- GitHub (`github`) is the source of truth for pull requests; Azure DevOps (`azure`) is the mirror, to be synced later (decided 2026-11-26). Raise and merge pull requests on GitHub only.
- Local `main` tracks `github/main`.
- Do not commit or merge directly on the mirror's `main`, so that the histories do not diverge.
- After a merge on the primary host: `git switch main`, `git pull <primary> main`, `git push <mirror> main`.

## 7. Azure DevOps access and work tracking (summary)

1. Point the Azure CLI at the organization and project (`az devops configure --defaults ...`).
2. Sign in with `az login --tenant <tenant-id> --allow-no-subscriptions`. A personal access token is the fallback.
3. Verify with `az repos list`.
4. Track work in Azure Boards in two Epics: platform and architecture (setup, architecture, infrastructure) and the weekly AI-200 plan.
5. Create the work items with `az boards work-item create`, after review.

Details, the full command list and the token option are in [AZURE-DEVOPS.md](AZURE-DEVOPS.md).

## Related documents

- [AZURE-DEVOPS.md](AZURE-DEVOPS.md): Azure CLI access, common commands, and work tracking in Azure Boards.
- [container-manual.md](container-manual.md): manual procedure for building, tagging, and pushing the CLI's container image to an Azure Container Registry.

## Notes

- The `.git` directory holds the repository history and is hidden by default. Do not edit it manually.
- `.gitignore` excludes build output and IDE state (`bin/`, `obj/`, `.vs/`).
