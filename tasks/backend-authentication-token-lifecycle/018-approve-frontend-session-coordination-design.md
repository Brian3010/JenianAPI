# 018 — Approve frontend refresh coordination and stale-response design

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** jenian-client — authentication design, coordinated with JenianAPI.
- **Traceability:** Specification §9 deferred frontend work; implementation plan §3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend handoff:** Separately owned frontend work, outside the backend implementation scope. Follow the separately approved frontend design; this task set does not select a coordination mechanism.

## Goal, scope, and acceptance criteria

Produce a reviewable design covering per-session coordination across tabs and Next.js instances, complete cookie forwarding, stale-response suppression, logout/account switching, outage handling, and return refresh. Define verification scenarios and any required shared infrastructure. Preserve the approved backend contract.

## Dependencies

- [Task 001: Define lifecycle contracts and failure outcomes](done/001-define-lifecycle-contracts.md)
- [Task 006: Centralize authentication cookies and HTTP failure mapping](006-centralize-auth-cookies-and-failures.md)

Implementation may use the documented contract before backend completion.

## Testing and verification requirements

Walk through concurrent refresh, A→B→C, delayed responses after logout/login, instance failure, and outages. Record how newer credentials remain protected. If backend changes are required, flag them for separate specification/plan approval.

Verification is required during implementation; these checks were not run as part of saving this task definition. Tests for the changed behavior belong with this task. Later integration tasks verify interactions and concurrency.

## Human input required

Yes — the user must approve the deferred frontend design. Blocks Tasks 019–022. Approval of this task set does not approve the design.

## Authorization boundary

Approval covers this task definition. Saving the task does not start implementation or authorize a deployed migration or deployment. Keep changes within the approved specification and plan; flag any required scope or contract revision for review.

