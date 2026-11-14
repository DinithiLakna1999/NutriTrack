# ---------- Stage 1: BUILD ----------
# FROM = the BASE IMAGE to start from. This one has the full .NET 10 SDK (compiler + tools).
# "AS build" names this stage so a later stage can copy files out of it.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# WORKDIR = the folder inside the image that later instructions run in (created if missing).
WORKDIR /src

# Copy ONLY the .csproj files first, then restore NuGet packages.
# Layers are cached: this layer only re-runs when a .csproj changes, not on every code edit.
# (Same reason the guide puts "pip install" before "COPY . .")
COPY NutriTrack.Domain/NutriTrack.Domain.csproj NutriTrack.Domain/
COPY NutriTrack.Cli/NutriTrack.Cli.csproj NutriTrack.Cli/
RUN dotnet restore NutriTrack.Cli/NutriTrack.Cli.csproj

# Now copy the rest of the source. "." on the left = the build context (the folder
# you run `docker build` from). "." on the right = the current WORKDIR (/src).
COPY . .

# RUN = executes a command at BUILD time; its result is baked into a layer.
# publish = compile + gather everything needed to run, into /app/publish.
RUN dotnet publish NutriTrack.Cli/NutriTrack.Cli.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: RUN ----------
# A fresh, much smaller base image: only the .NET runtime, no compiler or SDK.
# (Console app, so "runtime", not "aspnet" which is for web apps.)
FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app

# Copy ONLY the published output from the build stage. The SDK and source code
# stay behind in stage 1 and never reach the final image: this is a MULTI-STAGE build.
COPY --from=build /app/publish .

# ENTRYPOINT = the fixed command that runs when a container starts.
# Equivalent to typing: dotnet NutriTrack.Cli.dll
ENTRYPOINT ["dotnet", "NutriTrack.Cli.dll"]
