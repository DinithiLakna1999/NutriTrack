FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY NutriTrack.Cli/NutriTrack.Cli.csproj NutriTrack.Cli/
COPY NutriTrack.Domain/NutriTrack.Domain.csproj NutriTrack.Domain/
RUN dotnet restore NutriTrack.Cli/NutriTrack.Cli.csproj

COPY NutriTrack.Cli/ NutriTrack.Cli/
COPY NutriTrack.Domain/ NutriTrack.Domain/
RUN dotnet publish NutriTrack.Cli/NutriTrack.Cli.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "NutriTrack.Cli.dll"]
