# 009 — Recover exact duplicate refresh results during grace

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — lifecycle duplicate handling.
- **Traceability:** FR-05, FR-11, FR-13; AC-06–08, AC-18, AC-21; implementation plan §2–4.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend coordination:** Required with jenian-client.

## Goal, scope, and acceptance criteria

Consumed tokens younger than 20 seconds return their stored original pair and expiries without state changes. Concurrent A requests produce one successor. After A→B→C, duplicate A returns B; B can rotate immediately. Recovery works after a lost response, through another instance, and after restart.

## Dependencies

- [Task 008: Rotate current refresh credentials atomically](008-rotate-current-refresh-credentials.md)

## Testing and verification requirements

Compare exact token strings/expiries and persisted row counts. Use concurrent independent contexts and hosts; verify retries neither extend expiry nor restart grace.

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

This command targets the project introduced by Task 002 and is proposed/unverified until that project exists. Restore first when dependencies change. Required SQL configuration or SQL availability failures must fail the run, not silently skip it. Expected result: the task's SQL scenarios pass against SQL Server.

Verification is required during implementation; these checks were not run as part of saving this task definition. Tests for the changed behavior belong with this task. Later integration tasks verify interactions and concurrency.

## Human input required

No.

## Authorization boundary

Approval covers this task definition. Saving the task does not start implementation or authorize a deployed migration or deployment. Keep changes within the approved specification and plan; flag any required scope or contract revision for review.

