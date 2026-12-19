# 011 — Support credential-based, idempotent logout

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — lifecycle logout and both logout routes.
- **Traceability:** FR-08; AC-11–13; implementation plan §3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend coordination:** Required with jenian-client.

## Goal, scope, and acceptance criteria

Logout works without a valid JWT. Current or consumed credentials identify their active originating session, including consumed tokens beyond grace. Invalid, missing, expired, or revoked credentials produce successful cookie clearing without unrelated changes. Dependency outage returns `503` while clearing cookies.

## Dependencies

- [Task 006: Centralize authentication cookies and HTTP failure mapping](006-centralize-auth-cookies-and-failures.md)
- [Task 007: Create fresh regular sessions and replace identified sessions on login](007-create-and-replace-login-sessions.md)
- [Task 009: Recover exact duplicate refresh results during grace](009-recover-duplicate-refresh-results.md)
- [Task 010: Enforce reuse revocation, expiry precedence, and history retention](010-enforce-reuse-revocation-and-history-rules.md)

## Testing and verification requirements

Exercise expired/missing JWTs, historical credentials, repeated logout, old-session isolation, outage, and unexpected failure. Assert server-side state as well as response cookies/status.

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

