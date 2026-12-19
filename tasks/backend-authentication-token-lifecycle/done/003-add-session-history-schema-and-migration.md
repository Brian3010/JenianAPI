# 003 — Add session/history schema and invalidating migration

Status: Completed on 2026-12-19. Task definition approved on 2026-11-06.

## Ownership and traceability

- **Owning repository and affected area:** JenianAPI — Infrastructure auth persistence and migrations.
- **Traceability:** FR-12; AC-19–20; implementation plan §2.
- **Source specification:** [Backend Authentication and Token Lifecycle](../../../docs/specs/backend-authentication-token-lifecycle.md).
- **Source implementation plan:** [Technical implementation plan](../../../plans/backend-authentication-token-lifecycle.md).

## Goal, scope, and acceptance criteria

Add sessions, token history, and immutable duplicate-result storage with the approved indexes, binary token comparisons, UTC timestamps, and cascade relationships. The auth migration invalidates all legacy refresh credentials while preserving users and application data. Downgrade cannot restore invalidated sessions.

## Dependencies

- [Task 001: Define lifecycle contracts and failure outcomes](001-define-lifecycle-contracts.md)
- [Task 002: Establish isolated SQL Server and HTTP test fixtures](002-establish-auth-integration-test-fixtures.md)

## Testing and verification requirements

Upgrade a seeded pre-change database and create a fresh database. Verify token uniqueness, one current token per session, case-sensitive matching, cascade behavior, and preservation of users/data. Inspect migration context and snapshot.

### SQL verification

Run from the JenianAPI repository root with isolated SQL Server databases and test-only configuration:

```powershell
dotnet test tests/Jenian.Auth.IntegrationTests/Jenian.Auth.IntegrationTests.csproj --no-restore
```

This command targets the project introduced by Task 002. Configure `JENIAN_TEST_SQL_CONNECTION` for disposable SQL Server test databases. Restore first when dependencies change. Required SQL configuration or SQL availability failures must fail the run, not silently skip it. Expected result: the task's SQL scenarios pass against SQL Server.

Verification is required during implementation; these checks were not run as part of saving this task definition. Tests for the changed behavior belong with this task. Later integration tasks verify interactions and concurrency.

## Completion evidence

- Added `AuthSession` and `RefreshTokenHistoryEntry` to the auth context with required user/session foreign keys, cascade deletion, UTC `datetimeoffset` fields, nullable original rotation-result columns, and session lookup/eligibility indexes.
- Bound both refresh-token value columns to `varchar(88)` with `Latin1_General_100_BIN2` collation. Added global token uniqueness and the filtered unique session index for unconsumed tokens.
- Generated auth migration `20261218154819_AddAuthSessionHistory` and updated the corresponding context snapshot. The migration deletes legacy `RefreshTokens` rows before creating the new tables, preserving users and application data. The downgrade drops the new tables without restoring invalidated credentials.
- Verified the model and snapshot, fresh SQL Server database creation, seeded legacy upgrade and downgrade, case-sensitive lookup and duplicate-token rejection, the one-current-token constraint, retained consumed history and original results after a deadline extension, and user/session cascade deletion with unrelated data preserved.
- Verification on 2026-12-19: `dotnet build JenianAPI.sln --no-restore --verbosity quiet` passed with zero warnings and zero errors; the existing unit suite passed all 107 tests and the auth integration suite passed all 30 tests using `--no-build --no-restore`. Neither suite skipped tests. SQL tests used generated databases on local SQL Server.
- The legacy refresh-token table and its existing callers remain during the staged implementation. Task 004 and subsequent lifecycle tasks implement the new repository writes, enforce original-result immutability, and switch the authentication flows. No deployed migration or deployment was performed.

## Human input required

No for migration authoring/testing. Deployed migration execution remains separately authorized.

## Authorization boundary

Approval covers this task definition. Saving the task does not start implementation or authorize a deployed migration or deployment. Keep changes within the approved specification and plan; flag any required scope or contract revision for review.

