# Contributing

Welcome to the Mini Smart Parking Management System team! Read [AGENTS.md](AGENTS.md) for the full architecture rules and coding conventions.

## Onboarding a New Teammate

1. Clone the repository and switch to `dev`:
   ```bash
   git clone https://github.com/AhmedNasser-bug/mini-smart-parking.git
   cd mini-smart-parking
   git checkout dev
   ```
2. Verify your environment:
   ```bash
   dotnet --version          # expect 10.x
   dotnet test SmartParking.Server.slnf
   ```
3. Copy `.env.example` to `.env` and start the Docker stack:
   ```bash
   cp .env.example .env
   docker compose up -d --build
   ```
4. Add your name, student ID, and GitHub handle to `README.md`, `AGENTS.md`, and `docs/index.html` in your first PR.

## Branching & Commits

- Create feature branches from `dev`: `feature/<short-slug>` or `fix/<short-slug>`.
- Use Conventional Commits:
  - `feat: add JWT login endpoint`
  - `fix: handle concurrent slot reservation conflict`
  - `docs: document auth endpoints in docs/index.html`
  - `test: add reservation service unit tests`
  - `chore: bump Npgsql package`
- Open a PR into `dev`. Once CI is green, squash-merge.

## Pull Request Checklist

- [ ] `dotnet build SmartParking.Server.slnf` has zero warnings.
- [ ] `dotnet test SmartParking.Server.slnf` passes (including `LayerDependencyTests`).
- [ ] `docs/index.html` is updated if behavior, API, schema, or team changed.
- [ ] No secrets or `.env` files are committed.
