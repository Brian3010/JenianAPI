# Repository Guidelines

## Repository Overview

Jenian API is a .NET 9 backend for shift management, estimated pay calculations and end-of-day reporting, with demo accounts, Telegram integration and OCR-based extraction. The API is designed to be consumed through the separate Next.js frontend's Backend-for-Frontend (BFF).

## Architecture and Dependency Boundaries

The solution contains four projects under `src/`:

- `Jenian.Domain` — domain entities and business data structures.
- `Jenian.Application` — use cases, business logic, commands, DTOs and abstractions.
- `Jenian.Infrastructure` — EF Core, Identity, persistence, external integrations and background workers.
- `Jenian.API` — HTTP contracts, controllers, middleware and application hosting.

Keep Domain independent, business logic and abstractions in Application, persistence and external integrations in Infrastructure, and HTTP-specific concerns in API. Register services through the existing `AddApplication` and `AddInfrastructure` dependency-injection extensions.

## Development and Coding Guidelines

- Follow `.editorconfig` and nearby code conventions.
- Reuse existing services, abstractions and domain models where appropriate.
- Use constructor injection, asynchronous I/O and cancellation tokens.
- Follow existing `ServiceResult<T>`, `ApiResponse<T>` and error-handling conventions where applicable.
- Preserve public API contracts and frontend compatibility unless the requested change requires otherwise.
- Keep changes focused and avoid unrelated refactoring or formatting.

## Business Invariants

- Shift records are the source of truth for server-side pay calculations.
- Shift creation, updates, deletion and affected daily summary recalculation must remain atomic.
- Recalculate summaries using all remaining shifts for each affected user and work date, including previous and new dates after a shift is moved. Remove a summary when no shifts remain for its date.
- Use established timezone and work-date logic when grouping shifts and calculating pay cycles.
- Make changes to timezone, award rates, break handling, rounding, employment types, public holidays and pay-cycle behavior explicit and test them.
- Treat calculated pay as an estimate based on supported business rules.

## Security and Data Integrity

- Derive authenticated user identity from validated claims. Enforce ownership for all user-scoped reads and mutations, including reports, background jobs, shifts and pay summaries.
- Preserve JWT signature, issuer, audience and lifetime validation, user-existence checks, invite gating, and server-side session expiry and revocation.
- Preserve demo-account isolation, expiry and cleanup behavior.
- Preserve `HttpOnly`, `Secure` and `SameSite=Lax` cookie protections, rate limiting and production CORS restrictions.
- Make intended security changes explicit and test them.
- Never commit secrets or log tokens, cookies, passwords or credentials. Access secret-bearing configuration only when necessary and authorized.
- Preserve database uniqueness constraints and transaction boundaries. Keep migrations with their corresponding DbContext under `src/Jenian.Infrastructure/`:
  - `JenianAuthDbContext` — `Persistence/Migrations/`
  - `JenianDbContext` — `Persistence/Migrations/JenianDb/`
- Applying migrations, deploying changes or invoking deployed services requires task authorization.

## Build and Verification

Use the .NET SDK selected by `global.json`. Run checks proportionate to the requested change and restore dependencies when needed.

### Automated verification

```powershell
dotnet restore JenianAPI.sln
dotnet build JenianAPI.sln --no-restore
dotnet test JenianAPI.sln --no-restore
```

Check that solution-level test commands include all intended test projects. Run any relevant test suites outside the solution separately.

### Local application startup

```powershell
dotnet run --project src/Jenian.API
```

Consult `README.md` for local SQL Server and external service configuration. Startup may initialize external resources or apply migrations through `RUN_MIGRATIONS`. Confirm the environment and follow the migration and deployed-service authorization requirements above.

## Testing Guidelines

The current xUnit suite in `tests/Jenian.Application.Tests/` covers application services, controller behavior and EF Core InMemory report persistence and runs without SQL Server.

- Use xUnit `[Fact]` and `[Theory]` with descriptive `Method_Scenario_ExpectedOutcome` names.
- Prefer testing observable behavior through public interfaces where appropriate.
- Follow existing test organization and use deterministic test data, including fixed `TimeProvider` instances for time-dependent behavior. Use existing test doubles where appropriate.
- Add focused regression tests for changed business or security behavior. For bug fixes, reproduce the original failure in a regression test where practical.
- Verify ownership, failure paths and transaction behavior when affected.
- SQL Server-specific constraints, transactions and concurrency require verification against SQL Server. EF InMemory and fake transactions provide limited evidence for these behaviors. Use an isolated test database and test-only connection settings for SQL Server checks, following any applicable fixture or specification prerequisites.
- Report verification results and outstanding limitations, including unavailable integration test prerequisites.

## Collaboration Modes

All repository engineering, security and verification requirements apply in both modes.

- **Normal development:** The default mode. Investigate, implement, refactor and verify changes according to the user's request.
- **Mentoring:** Activated when the user explicitly invokes a mentoring skill or requests mentorship. Prioritize the user's independent reasoning, problem-solving and implementation. Modify repository files only when the user explicitly requests implementation or edits. Follow the relevant personal skill for detailed mentoring procedures.

Return to normal development when the user requests a mode switch.

## Scope and Change Management

- Follow agreed task requirements and acceptance criteria.
- Preserve existing user changes.
- Distinguish observed implementation behavior from documented requirements and architectural intent.
- Surface material ambiguities or conflicts before changing established business rules, security behavior or public contracts.
- Update this guide and relevant documentation when authorized changes make their guidance outdated, based on verified behavior.

## Documentation

Consult relevant sections of `README.md` for architecture, authentication, payroll, database setup, local development and deployment. Use applicable approved specifications and implementation plans when working on their associated features.

## Commit and Pull Request Guidelines

Keep commits focused with short imperative subjects. Pull requests should explain the problem, resulting behavior, verification and limitations. Link relevant issues and identify API contract, configuration or migration changes.
