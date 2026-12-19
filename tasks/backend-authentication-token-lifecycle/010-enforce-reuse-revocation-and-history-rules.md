# 010 — Enforce reuse revocation, expiry precedence, and history retention

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — lifecycle rejection paths and history rules.
- **Traceability:** FR-06–07, FR-12; AC-09–10, AC-19; implementation plan §2–3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).

## Goal, scope, and acceptance criteria

Matching consumed-token reuse at or after 20 seconds commits originating-session revocation before returning `401`. Session expiry/revocation overrides grace. Unknown/mismatched credentials cannot revoke another session. Historical credentials remain recognizable throughout active sliding sessions; no periodic regular-session purge is introduced.

## Dependencies

- [Task 009: Recover exact duplicate refresh results during grace](009-recover-duplicate-refresh-results.md)

## Testing and verification requirements

Test before/at/after grace and session deadlines, history after later rotations/extensions, and isolation from other sessions/users. A subsequent refresh proves reuse revocation persisted.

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

