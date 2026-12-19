# 014 — Adapt demo cleanup without deleting active history

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — demo cleanup and refresh repository integration.
- **Traceability:** FR-10, FR-12–13; AC-15, AC-19; implementation plan §2–3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).

## Goal, scope, and acceptance criteria

Adapt existing cleanup to session/history relationships and the approved locking protocol. Preserve its trigger, eligibility, batching, and domain-data cleanup behavior. Active-session history is retained; no new cleanup scheduler or frequency is added.

## Dependencies

- [Task 003: Add session/history schema and invalidating migration](done/003-add-session-history-schema-and-migration.md)
- [Task 004: Implement shared auth transactions, locks, and persistence adapters](004-implement-auth-transactions-and-persistence.md)
- [Task 013: Integrate demo sessions with the shared lifecycle](013-integrate-demo-session-lifecycle.md)

## Testing and verification requirements

Seed active, expired, and pending-deletion demos with domain records. Verify eligibility, complete eligible cleanup, protection of active data/history, and safe interaction with refresh/account ending.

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

