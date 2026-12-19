# 004 — Implement shared auth transactions, locks, and persistence adapters

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — Infrastructure persistence and Identity adapters.
- **Traceability:** FR-09, FR-11, FR-13; implementation plan §2.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).

## Goal, scope, and acceptance criteria

Implement the shared scoped auth-context transaction boundary, Identity gateway, exact credential lookup, SQL lifecycle clock, and transaction-owned per-user locks. Cross-user locks use deterministic ordering and the approved five-second timeout. Re-read authoritative state after locking; release locks on commit/rollback; handle negative lock return codes.

## Dependencies

- [Task 001: Define lifecycle contracts and failure outcomes](done/001-define-lifecycle-contracts.md)
- [Task 003: Add session/history schema and invalidating migration](done/003-add-session-history-schema-and-migration.md)

## Testing and verification requirements

Demonstrate mutual exclusion for one user, independent progress for different users, rollback across Identity/session writes, deterministic cross-user locking, timeout classification, and cancellation cleanup.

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

