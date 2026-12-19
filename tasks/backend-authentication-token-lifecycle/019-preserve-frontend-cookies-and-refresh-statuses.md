# 019 — Preserve replacement cookies and refresh failure statuses

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** jenian-client — BFF refresh route, shared fetch/cookie helpers, affected callers.
- **Traceability:** FR-04–05, FR-11; specification §9; implementation plan §3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend handoff:** Separately owned frontend work, outside the backend implementation scope. Follow the separately approved frontend design; this task set does not select a coordination mechanism.

## Goal, scope, and acceptance criteria

Forward/persist all replacement cookies and original expiries, including through retried requests and downstream error responses. Preserve refresh credentials on `500`/`503`; stop converting all refresh failures to `401`. Apply approved stale-response handling at cookie-write boundaries.

## Dependencies

- [Task 006: Centralize authentication cookies and HTTP failure mapping](006-centralize-auth-cookies-and-failures.md)
- [Task 018: Approve frontend refresh coordination and stale-response design](018-approve-frontend-session-coordination-design.md)

Requires approval of the design delivered by Task 018. Controlled responses can be used before the full backend is ready.

## Testing and verification requirements

Use controlled backend responses for `204`, `401`, `500`, and `503`. Verify cookie attributes/expiries, retry cookie headers, and forwarding on success/error paths.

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

