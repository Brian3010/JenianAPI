# 017 — Gate publishing/deployment on backend and SQL tests

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — CI workflow.
- **Traceability:** Non-functional SQL verification requirement; implementation plan §4–5.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).

## Goal, scope, and acceptance criteria

Provision disposable SQL Server in CI; run restore/build, existing tests, and integration tests before publishing/deployment. Missing SQL or any failed required test blocks downstream jobs. Preserve the separate controlled-release requirement for the breaking migration.

## Dependencies

- [Task 002: Establish isolated SQL Server and HTTP test fixtures](done/002-establish-auth-integration-test-fixtures.md)
- [Task 015: Verify cross-instance revocation races and failure recovery](015-verify-cross-instance-races-and-recovery.md)
- [Task 016: Complete authentication integration and security regression checks](016-complete-auth-integration-and-security-checks.md)

## Testing and verification requirements

Exercise successful and deliberately failing CI runs. Confirm isolated credentials are not logged and publication/deployment cannot proceed after test failure. Do not deploy to prove the gate.

Verification is required during implementation; these checks were not run as part of saving this task definition. Tests for the changed behavior belong with this task. Later integration tasks verify interactions and concurrency.

## Human input required

No additional design decision; CI execution requires the repository’s normal workflow permissions.

## Authorization boundary

Approval covers this task definition. Saving the task does not start implementation or authorize a deployed migration or deployment. Keep changes within the approved specification and plan; flag any required scope or contract revision for review.

