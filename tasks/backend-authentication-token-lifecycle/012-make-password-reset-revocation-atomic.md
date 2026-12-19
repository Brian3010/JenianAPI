# 012 — Make password reset and all-session revocation atomic

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — Identity reset and lifecycle orchestration.
- **Traceability:** FR-09; AC-14, AC-23; implementation plan §2–3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).

## Goal, scope, and acceptance criteria

Password reset changes the password and revokes every existing user session in one auth transaction. Failure of either operation persists neither change. Preserve password-reset delivery and validation conventions; regular access JWTs remain governed by existing validation.

## Dependencies

- [Task 004: Implement shared auth transactions, locks, and persistence adapters](004-implement-auth-transactions-and-persistence.md)
- [Task 005: Enforce access-JWT lifetimes and exact expiry rejection](005-enforce-access-jwt-expiry.md)
- [Task 006: Centralize authentication cookies and HTTP failure mapping](006-centralize-auth-cookies-and-failures.md)
- [Task 007: Create fresh regular sessions and replace identified sessions on login](007-create-and-replace-login-sessions.md)

## Testing and verification requirements

Inject failure before/after Identity saves and during revocation/commit. Check old/new password validity, all refresh sessions, unrelated users, and already-issued regular JWT behavior.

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

