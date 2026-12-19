# 020 — Align frontend logout and account switching with credential-based endpoints

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** jenian-client — login/demo/logout services and BFF routes.
- **Traceability:** FR-02, FR-08, FR-10; specification §9; implementation plan §3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend handoff:** Separately owned frontend work, outside the backend implementation scope. Follow the separately approved frontend design; this task set does not select a coordination mechanism.

## Goal, scope, and acceptance criteria

Call logout directly with existing cookies, without requiring JWT validation or refreshing first. Clear cookies while preserving backend outage status. Forward credentials/device ID for account switching and preserve replacement cookies. Remove the logout session-object log.

## Dependencies

- [Task 007: Create fresh regular sessions and replace identified sessions on login](007-create-and-replace-login-sessions.md)
- [Task 011: Support credential-based, idempotent logout](011-support-credential-based-logout.md)
- [Task 013: Integrate demo sessions with the shared lifecycle](013-integrate-demo-session-lifecycle.md)
- [Task 018: Approve frontend refresh coordination and stale-response design](018-approve-frontend-session-coordination-design.md)
- [Task 019: Preserve replacement cookies and refresh failure statuses](019-preserve-frontend-cookies-and-refresh-statuses.md)

Requires approval of the design delivered by Task 018.

## Testing and verification requirements

Test expired-JWT logout, backend `503`, same/cross-account login, demo-to-regular switch, and failed login. Inspect logs and verify delayed responses cannot undo the approved transition behavior.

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

