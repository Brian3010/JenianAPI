# 006 — Centralize authentication cookies and HTTP failure mapping

Status: Task definition approved on 2026-11-06; implementation not started.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — API authentication helpers.
- **Traceability:** FR-08, FR-11; implementation plan §3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../plans/backend-authentication-token-lifecycle.md).
- **Frontend coordination:** Required with jenian-client.

## Goal, scope, and acceptance criteria

Implement reusable cookie issuance/deletion using result expiries and existing cookie protections. Map classified failures to existing error envelopes and `401`/`503`/`500`. Refresh failures leave cookies unchanged; logout failures still clear cookies. Preserve absolute duplicate expiries and make credential-bearing responses non-cacheable.

## Dependencies

- [Task 001: Define lifecycle contracts and failure outcomes](done/001-define-lifecycle-contracts.md)

## Testing and verification requirements

Controller/helper tests inspect every cookie attribute, absolute expiry, deletion scope, response envelope, and failure status. Verify diagnostics do not contain injected sample credentials.

### Backend verification

Run from the JenianAPI repository root after restoring dependencies when required:

```powershell
dotnet build JenianAPI.sln --no-restore
dotnet test tests/Jenian.Tests/Jenian.Tests.csproj --no-restore
```

These are existing repository commands. Expected result: the build and all required tests pass.

Verification is required during implementation; these checks were not run as part of saving this task definition. Tests for the changed behavior belong with this task. Later integration tasks verify interactions and concurrency.

## Human input required

No.

## Authorization boundary

Approval covers this task definition. Saving the task does not start implementation or authorize a deployed migration or deployment. Keep changes within the approved specification and plan; flag any required scope or contract revision for review.

