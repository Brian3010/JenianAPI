# 016 — Complete authentication integration and security regression checks

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — authentication call sites, configuration, documentation, diagnostics.
- **Traceability:** FR-01–13 and non-functional constraints; implementation plan §2–5.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend coordination:** Required with jenian-client.

## Goal, scope, and acceptance criteria

Remove superseded token-manager persistence paths after all callers migrate. Remove obsolete cookie-duration configuration and update its deployment/documentation references. Confirm lifecycle policy resides in Application and auth transactions use the correct context. Add sanitized lifecycle diagnostics and preserve unrelated security behavior.

## Dependencies

- [Task 005: Enforce access-JWT lifetimes and exact expiry rejection](005-enforce-access-jwt-expiry.md)
- [Task 006: Centralize authentication cookies and HTTP failure mapping](006-centralize-auth-cookies-and-failures.md)
- [Task 007: Create fresh regular sessions and replace identified sessions on login](007-create-and-replace-login-sessions.md)
- [Task 008: Rotate current refresh credentials atomically](008-rotate-current-refresh-credentials.md)
- [Task 009: Recover exact duplicate refresh results during grace](009-recover-duplicate-refresh-results.md)
- [Task 010: Enforce reuse revocation, expiry precedence, and history retention](010-enforce-reuse-revocation-and-history-rules.md)
- [Task 011: Support credential-based, idempotent logout](011-support-credential-based-logout.md)
- [Task 012: Make password reset and all-session revocation atomic](012-make-password-reset-revocation-atomic.md)
- [Task 013: Integrate demo sessions with the shared lifecycle](013-integrate-demo-session-lifecycle.md)
- [Task 014: Adapt demo cleanup without deleting active history](014-adapt-demo-cleanup.md)

## Testing and verification requirements

Inspect all auth call sites/configuration references and captured logs containing test credentials. Regression-check invite gating, rate limits, ownership enforcement, and existing response conventions.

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

