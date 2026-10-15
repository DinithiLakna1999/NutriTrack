# Repo setup: local repo + GitHub + Azure DevOps

Living procedure. Update it whenever a step changes or gets done.

Last updated: 2026-10-15

## Status

| Step | State |
|---|---|
| Local repo created (Visual Studio, Local only) | Done |
| `CLAUDE.md` committed | Done |
| Empty GitHub repo created | Done |
| GitHub linked as `github` | Done (nothing pushed yet) |
| Rename `master` to `main` | Done (2026-10-15) |
| First push to GitHub | Pending |
| Empty Azure DevOps repo created | Done (`nutritrack-labs/NutriTrack`) |
| Azure DevOps linked as `azure` | Done (nothing pushed yet) |
| First push to Azure DevOps | Pending |

## 1. Create the local repo
Done in Visual Studio: **Git > Create Git Repository > Local**.
- Local path: `C:\Users\dinithi\Dinithi\NutriTrack`
- `.gitignore` template: Default (VisualStudio)
- Do **not** use the GitHub or Azure DevOps tabs here. Their **Create and Push** button publishes the code to a remote straight away.

Visual Studio makes the first commits (`.gitattributes` / `.gitignore`, then the project files).

## 2. Create the empty remote repos
Both repos must be **empty**: no README, no `.gitignore`, no license. Otherwise the first push is rejected because the histories differ.

**GitHub**
1. New repository, name `NutriTrack`, **Private**.
2. Leave README, `.gitignore` and license unticked.
3. Repo: `https://github.com/DinithiLakna1999/NutriTrack`

**Azure DevOps**
1. Go to `dev.azure.com`, open the organization.
2. Create a project if needed, then **Repos** > new repo named `NutriTrack`. Do not initialize it with a README.
3. Copy the **Clone URL**. It looks like `https://dev.azure.com/<organization>/<project>/_git/NutriTrack`.
4. The Azure portal link (`portal.azure.com`) is not a repo URL.
5. Repo URL: `https://nutritrack-labs@dev.azure.com/nutritrack-labs/NutriTrack/_git/NutriTrack`
6. Organization `nutritrack-labs`, project `NutriTrack` (Private, Git, Agile), repo `NutriTrack`.
7. Do not click **Initialize** on the empty repo page; it would add a README and break the first push.
8. Creating a new organization failed with "Maximum number of organizations reached", so an existing organization was used (now named `nutritrack-labs`).

## 3. Link the local repo to the remotes
Remote names: `github` = GitHub, `azure` = Azure DevOps. (`origin` is only Git's default name for a first remote; it is not special. The GitHub remote was added as `origin` and renamed with `git remote rename origin github`.)

GitHub (done 2026-10-15):

    git remote add github https://github.com/DinithiLakna1999/NutriTrack.git

Azure DevOps (done 2026-10-15). The Azure page suggests the name `origin`, but that name was already used for GitHub at the time, so the remote is named `azure`:

    git remote add azure https://nutritrack-labs@dev.azure.com/nutritrack-labs/NutriTrack/_git/NutriTrack

Check:

    git remote -v

This only changes local settings. Nothing is sent until you push.

## 4. Branch name
GitHub and Azure DevOps both default to `main`; Visual Studio created the local branch as `master`. Renamed before the first push, so no `master` branch ever reached the remotes:

    git branch -M main

Decision: `main`.

## 5. First push to each remote
The first push opens a sign-in window from Git Credential Manager. Sign in yourself; never paste passwords or tokens into chat or files.

    git push -u github main
    git push azure main


## 6. Day-to-day: keep both in sync
Push to both after commits:

    git push github
    git push azure

Optional: one `git push` for both by adding a second push URL to one remote. This hides which remote failed, so two pushes is the default.

## Notes and lessons
- A new file is untracked until `git add` stages it; `.gitignore` only blocks files, it never tracks them.
- `.git` is hidden on purpose. Never edit or delete it by hand.
- Visual Studio sometimes writes the solution and project files to disk late. Use **File > Save All** or close the solution, then check the files.
- Commands are run in the Terminal panel so they stay visible.
