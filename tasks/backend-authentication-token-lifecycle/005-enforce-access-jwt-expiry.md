# 005 — Enforce access-JWT lifetimes and exact expiry rejection

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — token generation and JWT validation.
- **Traceability:** FR-01; AC-01, AC-23; implementation plan §3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).

## Goal, scope, and acceptance criteria

Issue regular JWTs for 15 minutes and cap demo JWTs at their deadline. Set zero skew and reject at `now >= exp`. Preserve signature, issuer, audience, not-before, user-existence, and demo-status checks. Do not introduce regular-session or security-stamp revocation checks.

## Dependencies

- [Task 001: Define lifecycle contracts and failure outcomes](done/001-define-lifecycle-contracts.md)
- [Task 002: Establish isolated SQL Server and HTTP test fixtures](done/002-establish-auth-integration-test-fixtures.md)

## Testing and verification requirements

Test immediately before, at, and after expiry; invalid signatures/claims; deleted users; ended demos; and alignment between serialized JWT expiry and returned expiry.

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

