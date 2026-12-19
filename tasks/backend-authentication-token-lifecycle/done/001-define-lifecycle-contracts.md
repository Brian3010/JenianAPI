# 001 — Define lifecycle contracts and failure outcomes

Status: Completed on 2026-11-23. Task definition approved on 2026-11-06.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — Application authentication abstractions.
- **Traceability:** FR-03, FR-11, FR-13; implementation plan §2–3.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../../plans/backend-authentication-token-lifecycle.md).

## Goal, scope, and acceptance criteria

Define session persistence, auth transactions, lifecycle clock, and Identity gateway contracts. Define the shared token/cookie result and optional failure classification on `ServiceResult<T>`. Existing non-authentication consumers retain their behavior. Contracts distinguish rollback failures from reuse rejection that must commit revocation.

## Dependencies

None.

## Testing and verification requirements

Add focused tests demonstrating failure classification, unchanged existing result behavior, and complete token-result values. The solution remains buildable.

### Backend verification

Run from the JenianAPI repository root after restoring dependencies when required:

```powershell
dotnet build JenianAPI.sln --no-restore
dotnet test tests/Jenian.Tests/Jenian.Tests.csproj --no-restore
```

These are existing repository commands. Expected result: the build and all required tests pass.

Verification is required during implementation; these checks were not run as part of saving this task definition. Tests for the changed behavior belong with this task. Later integration tasks verify interactions and concurrency.

## Completion evidence

- Defined Application contracts for session persistence, auth transactions, lifecycle time, and Identity operations, with supporting snapshots.
- Added the complete token/cookie result and optional failure classification on `ServiceResult<T>`, preserving existing factory-call behavior.
- Defined explicit commit/rollback outcomes so reuse rejection can commit revocation while returning a credential failure.
- Added six focused test cases covering existing result behavior, failure classification, and complete token-result values.
- Verification on 2026-11-23: `dotnet build JenianAPI.sln --no-restore` passed with zero warnings and zero errors; `dotnet test tests/Jenian.Tests/Jenian.Tests.csproj --no-restore --no-build` passed all 107 tests, with none skipped.
- SQL implementations, locking/concurrency behavior, HTTP integration, and JWT refactoring remain for later tasks and are not verified by this contract task. No migration or deployment was performed.

## Human input required

No.

## Authorization boundary

Approval covers this task definition. Saving the task does not start implementation or authorize a deployed migration or deployment. Keep changes within the approved specification and plan; flag any required scope or contract revision for review.

