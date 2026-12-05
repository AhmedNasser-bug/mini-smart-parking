# syntax=docker/dockerfile:1
# Tier 2: SmartParking.Api (multi-stage build). Build context = repository root.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props ./
COPY src/Shared/SmartParking.Contracts/*.csproj src/Shared/SmartParking.Contracts/
COPY src/Data/SmartParking.Data/*.csproj src/Data/SmartParking.Data/
COPY src/Business/SmartParking.Business/*.csproj src/Business/SmartParking.Business/
COPY src/Business/SmartParking.Api/*.csproj src/Business/SmartParking.Api/
RUN dotnet restore src/Business/SmartParking.Api/SmartParking.Api.csproj
COPY src/ src/
RUN dotnet publish src/Business/SmartParking.Api/SmartParking.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
# curl is only used by the container healthcheck.
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s --start-period=20s --retries=5 CMD curl -fs http://localhost:8080/health || exit 1
ENTRYPOINT ["dotnet", "SmartParking.Api.dll"]
