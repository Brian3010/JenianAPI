# 021 — Implement shared refresh coordination and stale-response protection

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** jenian-client — shared session coordination.
- **Traceability:** FR-05, FR-13; specification §9; implementation plan §3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend handoff:** Separately owned frontend work, outside the backend implementation scope. Follow the separately approved frontend design; this task set does not select a coordination mechanism.

## Goal, scope, and acceptance criteria

Implement the approved mechanism so concurrent callers share refresh results across tabs and Next.js instances. Delayed success/error responses cannot overwrite or clear newer credentials after rotation, login, or logout. Coordination remains isolated between sessions.

## Dependencies

- [Task 018: Approve frontend refresh coordination and stale-response design](018-approve-frontend-session-coordination-design.md)
- [Task 019: Preserve replacement cookies and refresh failure statuses](019-preserve-frontend-cookies-and-refresh-statuses.md)
- [Task 020: Align frontend logout and account switching with credential-based endpoints](020-align-frontend-logout-and-account-switching.md)

Requires approval of the design delivered by Task 018 and any infrastructure approved there.

## Testing and verification requirements

Run the design’s repeatable concurrency checks across at least two frontend instances. Delay/reorder responses, interrupt a coordinator, and verify recovery without credential leakage or cross-session interference.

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

No additional design input after Task 018; provision any infrastructure identified there before verification.

## Authorization boundary

Approval covers this task definition. Saving the task does not start implementation or authorize a deployed migration or deployment. Keep changes within the approved specification and plan; flag any required scope or contract revision for review.

