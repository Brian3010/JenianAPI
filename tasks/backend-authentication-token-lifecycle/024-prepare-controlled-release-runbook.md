# 024 — Prepare the controlled-release runbook and readiness handoff

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — release documentation, coordinated with jenian-client.
- **Traceability:** FR-12–13; implementation plan §5.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend coordination:** Required with jenian-client.

## Goal, scope, and acceptance criteria

Document artifact compatibility, test gates, frontend readiness, clock/database/signing prerequisites, draining old instances, one-time auth migration, smoke checks, sanitized monitoring, and roll-forward recovery. State explicitly that sessions are invalidated and rollback does not restore them.

## Dependencies

- [Task 017: Gate publishing/deployment on backend and SQL tests](017-gate-publishing-on-backend-and-sql-tests.md)
- [Task 023: Verify cross-repository behavior and rehearse the migration](023-verify-cross-repository-behavior-and-migration.md)

## Testing and verification requirements

Review the runbook against disposable-environment rehearsal evidence. Confirm no step allows mixed old/new authentication implementations against the changed schema and no deployed migration/deployment has occurred.

Verification is required during implementation; these checks were not run as part of saving this task definition. Tests for the changed behavior belong with this task. Later integration tasks verify interactions and concurrency.

## Human input required

Yes for subsequent rollout execution — the user must supply environment, release timing, and explicit authorization. Runbook preparation itself can complete without deployment approval.

## Authorization boundary

Approval covers this task definition. Saving the task does not start implementation or authorize a deployed migration or deployment. Keep changes within the approved specification and plan; flag any required scope or contract revision for review.

