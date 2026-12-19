# 022 — Implement return refresh and failure-aware session UX

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** jenian-client — session entry/return and refresh UI.
- **Traceability:** FR-04, FR-07, FR-11; specification §9; implementation plan §3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend handoff:** Separately owned frontend work, outside the backend implementation scope. Follow the separately approved frontend design; this task set does not select a coordination mechanism.

## Goal, scope, and acceptance criteria

Trigger successful refresh when needed on return. Session expiry/reuse rejection leads to sign-in; temporary server failures preserve credentials and show recoverable behavior. Returning users cannot remain in a redirect loop based only on cookie presence.

## Dependencies

- [Task 019: Preserve replacement cookies and refresh failure statuses](019-preserve-frontend-cookies-and-refresh-statuses.md)
- [Task 021: Implement shared refresh coordination and stale-response protection](021-implement-shared-frontend-refresh-coordination.md)

## Testing and verification requirements

Use controlled time and responses to test return within/after seven days, demo expiry, missing access cookie, reuse rejection, and temporary outage. Confirm ordinary API traffic does not substitute for refresh.

### Frontend verification

Run from the jenian-client repository root with dependencies and test configuration available:

```powershell
npm run lint
npx tsc --noEmit
npm run build
```

These commands are confirmed from repository guidance. Also perform the browser/BFF checks specified above. No frontend test runner is assumed; define and document any runner required by the approved frontend design. Expected result: checks pass and the specified session/cookie behavior is observed.

Verification is required during implementation; these checks were not run as part of saving this task definition. Tests for the changed behavior belong with this task. Later integration tasks verify interactions and concurrency.

## Human input required

No additional input after Task 018.

## Authorization boundary

Approval covers this task definition. Saving the task does not start implementation or authorize a deployed migration or deployment. Keep changes within the approved specification and plan; flag any required scope or contract revision for review.

