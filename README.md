# Mini Smart Parking Management System

[![CI](https://github.com/AhmedNasser-bug/mini-smart-parking/actions/workflows/ci.yml/badge.svg)](https://github.com/AhmedNasser-bug/mini-smart-parking/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)
![MAUI + Blazor](https://img.shields.io/badge/UI-MAUI%20%2B%20Blazor-0ea5e9)
![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-336791?logo=postgresql&logoColor=white)
![Docker Compose](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)

A cross-platform, three-tier **.NET 10** course project for viewing available parking slots, reserving a slot (`Available` → `Occupied`), and releasing it (`Occupied` → `Available`) — running both as a **containerized full-stack web app** via Docker Compose and as a **native .NET MAUI Blazor Hybrid app** (Android, Windows, iOS, macOS) sharing one UI library.

> **Documentation deliverable:** Open [`docs/index.html`](docs/index.html) in a browser (or run `python3 -m http.server -d docs 8000`) for the printable, Mermaid-powered project report.

---

## First Screenshot & Docker Demo

![Mini Smart Parking — Live Docker Web App](docs/screenshots/app-first-screenshot.png)

- **Walkthrough Video (Docker Compose launch + live web app):** [`docs/screenshots/docker-app-demo.mp4`](docs/screenshots/docker-app-demo.mp4)
- **Implemented Milestones (Phases 1–3):**
  - **Phase 1 — Authentication:** `POST /api/auth/register`, `POST /api/auth/login`, `GET /api/auth/me` with PBKDF2-SHA256 password hashing and HS256 JWT Bearer tokens.
  - **Phase 2 — Live Parking Slots:** `GET /api/slots` (with optional `?zone=` filtering) backed by PostgreSQL 17 and 12 seeded bays (`A1`–`A6`, `B1`–`B6`).
  - **Phase 3 — Atomic Reserve & Release:** `GET /api/reservations/active`, `POST /api/reservations`, and `POST /api/reservations/{id}/release` enforcing single-active-reservation rules with transactions, PostgreSQL `xmin` concurrency tokens, and partial unique indexes.

---

## Architecture

```mermaid
flowchart LR
    subgraph P["Tier 1 · Presentation"]
        MAUI["SmartParking.Maui\n(Android / Windows / iOS / macOS)"]
        WEB["SmartParking.Web\n(Blazor Web App · Docker)"]
        UI["SmartParking.UI\n(Shared Razor UI)"]
        CL["SmartParking.ApiClient\n(Typed HttpClient)"]
        MAUI --> UI
        WEB --> UI
        UI --> CL
    end
    subgraph B["Tier 2 · Business / API"]
        API["SmartParking.Api\n(ASP.NET Core + OpenAPI)"]
        BL["SmartParking.Business\n(Services & Rules)"]
        API --> BL
    end
    subgraph D["Tier 3 · Data"]
        DAL["SmartParking.Data\n(EF Core + Npgsql)"]
        PG[("PostgreSQL 17")]
        DAL --> PG
    end
    CT["SmartParking.Contracts\n(Shared DTOs)"]
    CL -- "HTTP / JSON" --> API
    BL --> DAL
    CL -.-> CT
    API -.-> CT
```

---

## Quick Start (Docker Compose)

```bash
cp .env.example .env
docker compose up -d --build
```

| Service | URL | Notes |
|---|---|---|
| **Web App** (`web`) | http://localhost:8080 | Blazor Web App hosting `SmartParking.UI` |
| **API Health** (`api`) | http://localhost:5080/health | Reports API + PostgreSQL connectivity |
| **API Docs** (`api`) | http://localhost:5080/scalar | Interactive Scalar OpenAPI reference |
| **Database** (`db`) | internal `db:5432` | PostgreSQL 17 with persistent `pgdata` volume |

Stop and remove containers/volumes:

```bash
docker compose down -v
```

### Running Locally (without Docker)

```bash
dotnet build SmartParking.Server.slnf
dotnet test SmartParking.Server.slnf
```

To build/run the native MAUI app (requires the `maui` workload on Windows/macOS, or `maui-android` on Linux):

```bash
dotnet build src/Presentation/SmartParking.Maui/SmartParking.Maui.csproj -f net10.0-android
```

---

## Repository Structure

```text
├── AGENTS.md                         # Rules for AI agents and contributors
├── CONTRIBUTING.md                   # Branching, commits, and onboarding
├── docker-compose.yml                # db + api + web three-tier stack
├── SmartParking.slnx                 # Full solution (includes MAUI)
├── SmartParking.Server.slnf          # Server/CI filter (excludes MAUI)
├── docs/
│   ├── index.html                    # Printable visual documentation deliverable
│   └── screenshots/                  # First app screenshot and Docker walkthrough video
├── src/
│   ├── Presentation/
│   │   ├── SmartParking.UI/          # Shared Razor pages, layout, theme
│   │   ├── SmartParking.Web/         # Blazor Web head + Dockerfile
│   │   ├── SmartParking.Maui/        # MAUI Blazor Hybrid head
│   │   └── SmartParking.ApiClient/   # Typed HttpClient
│   ├── Business/
│   │   ├── SmartParking.Api/         # ASP.NET Core host + Dockerfile
│   │   └── SmartParking.Business/    # Domain services and rules
│   ├── Data/
│   │   └── SmartParking.Data/        # ParkingDbContext, entities, migrations
│   └── Shared/
│       └── SmartParking.Contracts/   # Shared DTOs and enums
└── tests/
    ├── SmartParking.Api.Tests/       # Integration and smoke tests
    └── SmartParking.ArchitectureTests/ # Enforces three-tier boundaries
```

---

## Team

| Name | Student ID | GitHub | Role |
|---|---|---|---|
| Ahmed Nasser | `202304446` | [@AhmedNasser-bug](https://github.com/AhmedNasser-bug) | Team Lead |
| *Seat open* | *TBD* | — | Backend / API |
| *Seat open* | *TBD* | — | Frontend / MAUI |
| *Seat open* | *TBD* | — | DevOps / Testing |

See [CONTRIBUTING.md](CONTRIBUTING.md) and [AGENTS.md](AGENTS.md) before opening your first PR.
