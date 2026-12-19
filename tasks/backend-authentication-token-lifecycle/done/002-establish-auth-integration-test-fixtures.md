# 002 — Establish isolated SQL Server and HTTP test fixtures

Status: Completed on 2026-12-17. Task definition approved on 2026-11-06.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — new authentication integration-test project.
- **Traceability:** FR-13; implementation plan §4.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../../plans/backend-authentication-token-lifecycle.md).

## Goal, scope, and acceptance criteria

Add the planned integration-test project, configurable local SQL connection, isolated database lifecycle, two independently scoped API hosts, clock controls, fault injection, and synchronization barriers. Replace external integrations/workers so tests cannot contact real services. Missing SQL configuration or unavailable SQL fails the integration run.

## Dependencies

None.

## Testing and verification requirements

A smoke test persists data through one scope and reads it through another. Fixture disposal removes only its own disposable databases. Application-context fixtures are available where demo cleanup needs them.

### Backend verification

Run from the JenianAPI repository root after restoring dependencies when required:

```powershell
dotnet build JenianAPI.sln --no-restore
dotnet test tests/Jenian.Tests/Jenian.Tests.csproj --no-restore
```

These are existing repository commands. Expected result: the build and all required tests pass.

### SQL verification

Run from the JenianAPI repository root with isolated SQL Server databases and test-only configuration:

```powershell
dotnet test tests/Jenian.Auth.IntegrationTests/Jenian.Auth.IntegrationTests.csproj --no-restore
```

This command runs the integration-test project introduced by this task. Configure `JENIAN_TEST_SQL_CONNECTION` with a test-only SQL Server connection whose identity can create and delete disposable databases. The fixture overrides the database name with generated `JenianAuthTests_` and `JenianAppTests_` names. Restore first when dependencies change. Required SQL configuration or SQL availability failures must fail the run, not silently skip it. Expected result: the task's SQL scenarios pass against SQL Server.

Verification is required during implementation; these checks were not run as part of saving this task definition. Tests for the changed behavior belong with this task. Later integration tasks verify interactions and concurrency.

## Completion evidence

- Added `tests/Jenian.Auth.IntegrationTests` to the solution, using SQL Server and the existing auth/application migrations.
- Added configurable SQL setup through `JENIAN_TEST_SQL_CONNECTION`, fresh contexts, and distinct generated auth/application databases per fixture. Cleanup checks database ownership before deletion.
- Verified auth and application data persist across fresh contexts. Separate API hosts and DI scopes share the same fixture databases, and both HTTP clients return `401 Unauthorized` for unauthenticated `GET /api/Auth/get-me` requests.
- Verified disposing one initialized fixture deletes only its database pair while another fixture's databases and persisted auth/application records remain usable.
- Isolated test-host configuration from local application settings, disabled host startup migrations, replaced external integration interfaces with strict mocks, and removed the three application workers from test hosts.
- Registered one controllable clock under both `TimeProvider` and `IAuthLifecycleClock`. Tests verify both hosts observe the same clock advance.
- Added and verified one-shot save-failure injection and asynchronous save barriers, including SQL-backed tests across independent hosts.
- Verification on 2026-12-17: `dotnet build JenianAPI.sln --no-restore --verbosity quiet` passed with zero warnings and zero errors; `dotnet test tests/Jenian.Tests/Jenian.Tests.csproj --no-build --no-restore --verbosity quiet` passed all 107 tests; `dotnet test tests/Jenian.Auth.IntegrationTests/Jenian.Auth.IntegrationTests.csproj --no-build --no-restore --verbosity quiet` passed all 18 tests. Neither suite skipped tests.
- Local SQL Server metadata checks found zero generated auth/application test databases before and after the full integration run.
- Additional focused integration runs with missing SQL configuration and an unreachable loopback SQL endpoint each exited with code 1 and failed the selected test rather than skipping it. The missing configuration reported the required environment-variable error; the unavailable endpoint reported a SQL exception.
- Verification used local SQL Server. Disposable SQL Server in CI and publishing gates remain for Task 017; CI was not exercised here. No deployed migration or deployment was performed.

## Human input required

No. Disposable SQL Server in CI was already selected.

## Authorization boundary

Approval covers this task definition. Saving the task does not start implementation or authorize a deployed migration or deployment. Keep changes within the approved specification and plan; flag any required scope or contract revision for review.

