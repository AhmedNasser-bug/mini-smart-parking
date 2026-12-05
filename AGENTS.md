# Agent & Contributor Rules — Mini Smart Parking Management System

This file is the single source of truth for AI coding agents and human contributors working on this repository. Read it before making changes.

## 1. Project Context

- **Project:** Mini Smart Parking Management System (Course Project)
- **Team Lead:** Ahmed Nasser (ID: `202304446`, GitHub: `@AhmedNasser-bug`)
- **Teammates:** Open seats — add new members to the table below and to `docs/index.html` when they join.

| Name | Student ID | GitHub | Role |
|---|---|---|---|
| Ahmed Nasser | `202304446` | `@AhmedNasser-bug` | Team Lead / Architecture |
| *TBD* | *TBD* | *TBD* | Backend / API |
| *TBD* | *TBD* | *TBD* | Frontend / MAUI |
| *TBD* | *TBD* | *TBD* | DevOps / Testing |

- **Core concept:** Users view available parking slots, reserve an available slot (status → `Occupied`), and release it when leaving (status → `Available`).
- **Dual delivery goal:**
  1. **Cross-platform .NET MAUI Blazor Hybrid** app (Android, Windows, iOS, macOS) sharing one Razor UI library (`SmartParking.UI`).
  2. **Containerized Full-Stack Web App** deployed with **Docker Compose** (`web` + `api` + `db`).

---

## 2. Architecture Contract (Three-Tier)

```
Tier 1 · Presentation: SmartParking.Maui / SmartParking.Web → SmartParking.UI → SmartParking.ApiClient
Tier 2 · Business/API: SmartParking.Api → SmartParking.Business
Tier 3 · Data:         SmartParking.Data → PostgreSQL 17
Shared DTOs:           SmartParking.Contracts (zero dependencies)
```

### Allowed Project References (enforced by `SmartParking.ArchitectureTests`)

| Project | May reference | Must NOT reference |
|---|---|---|
| `SmartParking.Contracts` | *(none)* | anything |
| `SmartParking.Data` | `Contracts` (enum only) | `Business`, `Api`, `Presentation` |
| `SmartParking.Business` | `Data`, `Contracts` | `Api`, `Presentation` |
| `SmartParking.Api` | `Business`, `Contracts` | `Data` directly, `Presentation` |
| `SmartParking.ApiClient` | `Contracts` | anything server-side |
| `SmartParking.UI` | `ApiClient`, `Contracts` | anything server-side |
| `SmartParking.Web` | `UI`, `ApiClient`, `Contracts` | anything server-side |
| `SmartParking.Maui` | `UI`, `ApiClient`, `Contracts` | anything server-side |

**Where code belongs:**
- EF Core entities, `DbContext`, migrations → `SmartParking.Data`
- Business rules, validation, domain services, password hashing, JWT generation → `SmartParking.Business`
- HTTP endpoints, auth middleware, OpenAPI config, DI bootstrap → `SmartParking.Api`
- Request/response records & enums crossing HTTP → `SmartParking.Contracts`
- Typed `HttpClient` calls → `SmartParking.ApiClient`
- Razor pages, components, CSS → `SmartParking.UI`
- Platform/host wiring only → `SmartParking.Web` and `SmartParking.Maui`

---

## 3. Tech Stack & Versions

- **.NET 10 (LTS)** — `net10.0` (MAUI: `net10.0-android;net10.0-ios;net10.0-maccatalyst;net10.0-windows10.0.19041.0`)
- **UI:** Blazor Razor Class Library hosted by both MAUI Blazor Hybrid and Blazor Web App (Interactive Server)
- **API:** ASP.NET Core Minimal APIs + OpenAPI + Scalar (`/scalar`)
- **Database:** PostgreSQL 17 (`postgres:17-alpine`) via EF Core 10 + Npgsql 10
- **Tests:** xUnit + `WebApplicationFactory`
- **Containers:** Docker multi-stage builds + `docker compose`

---

## 4. Coding Conventions

- File-scoped namespaces, nullable reference types enabled, `TreatWarningsAsErrors` enabled (except MAUI head).
- **Async all the way:** pass `CancellationToken` through every endpoint, service, and EF query.
- **DTOs only at boundaries:** never return EF Core entities (`User`, `ParkingSlot`, `Reservation`) from API endpoints or services; map to `SmartParking.Contracts` records.
- **Constructor dependency injection** (primary constructors preferred).
- **Errors:** return Problem Details (`TypedResults.Problem` / `Conflict` / `BadRequest` / `NotFound`) from the API.
- **No secrets in code or git:** load DB passwords and JWT keys from environment variables / `.env`.

---

## 5. Canonical Business Rules

1. A parking slot is either `Available` or `Occupied`.
2. Only an `Available` slot can be reserved.
3. A user may hold **at most one active reservation** (`ReleasedAtUtc IS NULL`) at a time.
4. Only the user who created the active reservation (or an `Admin`) may release it.
5. Reserve and release operations must be **atomic/transactional** and use the slot's optimistic concurrency token (`ParkingSlot.Version` mapped to PostgreSQL `xmin`) plus the partial unique indexes in `ParkingDbContext`.

---

## 6. Mandatory Documentation Rule

> **Every PR that adds or changes features, endpoints, schema, deployment, or team members MUST update `docs/index.html` in the same PR.**

- **Deliverable:** `docs/index.html` is a clean, visually appealing, **print-ready** HTML document (used for pretty printing / Save as PDF).
- **Keep it uncluttered:** single-page report layout with clear sections, crisp typography, generous whitespace, and `@media print` rules so page breaks never split cards or diagrams awkwardly.
- **Approved CDN libraries (pinned versions):**
  - **Mermaid 11** for all diagrams (architecture, Docker topology, ERD, state machine, sequence). Never commit static screenshots of diagrams — always keep diagrams as Mermaid source so they stay diffable.
  - **Lucide** for clean icons.
  - **Google Fonts** (`Inter` + `JetBrains Mono`) with system fallbacks.
- Keep `README.md` in sync if setup commands or ports change.

---

## 7. Git Workflow

- **Branches:** `main` (always green) ← `dev` (integration) ← `feature/<issue>-<slug>` or `fix/<issue>-<slug>`.
- **Commits:** Conventional Commits (`feat:`, `fix:`, `docs:`, `chore:`, `test:`, `refactor:`).
- Once teammates join, never push directly to `main` — open a PR and squash-merge after CI passes.

---

## 8. Docker Rules

- Every server-side container uses a multi-stage Dockerfile (`sdk:10.0` → `aspnet:10.0`) and runs as non-root `USER app`.
- Every service in `docker-compose.yml` has a `healthcheck` and startup ordering uses `condition: service_healthy`.
- Never bake `.env` or secrets into an image.

---

## 9. Testing & Definition of Done

Before opening a PR or claiming a task is done:
1. `dotnet build SmartParking.Server.slnf` succeeds with zero warnings.
2. `dotnet test SmartParking.Server.slnf` passes (including `SmartParking.ArchitectureTests`).
3. New business rules have unit/integration tests.
4. `docker compose build` succeeds if Dockerfiles or `.csproj` files changed.
5. `docs/index.html` is updated if behavior, API, schema, or team changed.

---

## 10. Never Do

- Never commit `.env`, passwords, tokens, or `bin/`/`obj/`.
- Never add a project reference that violates Section 2 (or weaken `LayerDependencyTests`).
- Never bypass `SmartParking.Api` by connecting `SmartParking.UI`/`Web`/`Maui` directly to PostgreSQL.
- Never replace Mermaid diagrams in `docs/index.html` with raster screenshots.
