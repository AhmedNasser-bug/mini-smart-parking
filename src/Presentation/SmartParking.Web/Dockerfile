# syntax=docker/dockerfile:1
# Tier 1: SmartParking.Web (Blazor Web App hosting the shared UI). Build context = repository root.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props ./
COPY src/Shared/SmartParking.Contracts/*.csproj src/Shared/SmartParking.Contracts/
COPY src/Presentation/SmartParking.ApiClient/*.csproj src/Presentation/SmartParking.ApiClient/
COPY src/Presentation/SmartParking.UI/*.csproj src/Presentation/SmartParking.UI/
COPY src/Presentation/SmartParking.Web/*.csproj src/Presentation/SmartParking.Web/
RUN dotnet restore src/Presentation/SmartParking.Web/SmartParking.Web.csproj
COPY src/Shared/ src/Shared/
COPY src/Presentation/SmartParking.ApiClient/ src/Presentation/SmartParking.ApiClient/
COPY src/Presentation/SmartParking.UI/ src/Presentation/SmartParking.UI/
COPY src/Presentation/SmartParking.Web/ src/Presentation/SmartParking.Web/
# Omit --no-restore so .NET 10 Razor SDK includes _framework/blazor.web.js once .razor files are present.
RUN dotnet publish src/Presentation/SmartParking.Web/SmartParking.Web.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s --start-period=20s --retries=5 CMD curl -fs http://localhost:8080/healthz || exit 1
ENTRYPOINT ["dotnet", "SmartParking.Web.dll"]
