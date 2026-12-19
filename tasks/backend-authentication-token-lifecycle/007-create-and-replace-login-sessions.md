# 007 — Create fresh regular sessions and replace identified sessions on login

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — Application lifecycle service, Identity login, login endpoint.
- **Traceability:** FR-02; AC-02–04; implementation plan §3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend coordination:** Required with jenian-client.

## Goal, scope, and acceptance criteria

Successful login creates fresh credentials and a seven-day deadline, retaining a valid existing device ID. Matching previous credentials identify only the session to replace, including cross-account login. Missing/unrecognized credentials permit login without revoking unrelated sessions. Failed login changes no existing session. Verify passwords under the user lock.

## Dependencies

- [Task 004: Implement shared auth transactions, locks, and persistence adapters](004-implement-auth-transactions-and-persistence.md)
- [Task 005: Enforce access-JWT lifetimes and exact expiry rejection](005-enforce-access-jwt-expiry.md)
- [Task 006: Centralize authentication cookies and HTTP failure mapping](006-centralize-auth-cookies-and-failures.md)

## Testing and verification requirements

Cover same-account/cross-account replacement, mismatched devices, missing credentials, failed login, transactional failure, and password reset completing before login verification. Old-session credentials cannot revoke the replacement.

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

