# 023 — Verify cross-repository behavior and rehearse the migration

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI and jenian-client — combined verification.
- **Traceability:** AC-01–23 and specification §9 frontend dependencies; implementation plan §4–5.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend coordination:** Required with jenian-client.

## Goal, scope, and acceptance criteria

Run the complete backend acceptance matrix and frontend handoff scenarios using compatible instances. Rehearse upgrade from a legacy seeded database and fresh sign-in afterward. Record evidence, limitations, and unresolved failures.

## Dependencies

- [Task 014: Adapt demo cleanup without deleting active history](014-adapt-demo-cleanup.md)
- [Task 015: Verify cross-instance revocation races and failure recovery](015-verify-cross-instance-races-and-recovery.md)
- [Task 016: Complete authentication integration and security regression checks](016-complete-auth-integration-and-security-checks.md)
- [Task 017: Gate publishing/deployment on backend and SQL tests](017-gate-publishing-on-backend-and-sql-tests.md)
- [Task 019: Preserve replacement cookies and refresh failure statuses](019-preserve-frontend-cookies-and-refresh-statuses.md)
- [Task 020: Align frontend logout and account switching with credential-based endpoints](020-align-frontend-logout-and-account-switching.md)
- [Task 021: Implement shared refresh coordination and stale-response protection](021-implement-shared-frontend-refresh-coordination.md)
- [Task 022: Implement return refresh and failure-aware session UX](022-implement-return-refresh-and-failure-aware-ux.md)

## Testing and verification requirements

Cover multi-tab/multi-instance refresh, lost responses, account switching, logout outage, password reset, demo ending, history retention, and inactivity boundaries. Migration rehearsal uses disposable databases only.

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

### Frontend verification

Run from the jenian-client repository root with dependencies and test configuration available:

```powershell
npm run lint
npx tsc --noEmit
npm run build
```

These commands are confirmed from repository guidance. Also perform the browser/BFF checks specified above. No frontend test runner is assumed; define and document any runner required by the approved frontend design. Expected result: checks pass and the specified session/cookie behavior is observed.

### Combined verification

Use compatible backend/frontend test instances, isolated SQL Server, controllable clocks, and delayed/failing-response scenarios. No deployed services are required. Expected result: all specified cross-repository scenarios pass with evidence and any limitations recorded.

Verification is required during implementation; these checks were not run as part of saving this task definition. Tests for the changed behavior belong with this task. Later integration tasks verify interactions and concurrency.

## Human input required

No, provided the approved test infrastructure is available.

## Authorization boundary

Approval covers this task definition. Saving the task does not start implementation or authorize a deployed migration or deployment. Keep changes within the approved specification and plan; flag any required scope or contract revision for review.

