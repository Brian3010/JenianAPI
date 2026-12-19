cod# Backend Authentication and Token Lifecycle — Technical Implementation Plan

## 1. Basis and current implementation

Implement the approved [specification](../docs/specs/backend-authentication-token-lifecycle.md), preserving its lifecycle policy and existing repository architecture.

This plan was reviewed and approved for saving to repository-root `plans/backend-authentication-token-lifecycle.md`. Implementation, task creation, migration execution, and deployment are not authorized by saving this plan.

| Area | Current implementation | Proposed change |
|---|---|---|
| Access JWTs | Login, refresh, and demo creation use 30 minutes; validation has default skew. | Issue 15-minute JWTs, cap demo JWTs at their deadline, and reject at expiry. |
| Refresh credentials | One mutable row; refresh reuses the token and extends its expiry. Some helper queries match token **or** device. | Explicit sessions, exact token-and-device matching, rotation, and retained history. |
| Duplicate refresh | No persisted rotation result or concurrency coordination. | Persist each consumed token’s original result in SQL Server and serialize lifecycle changes. |
| Login replacement | Reuses supplied refresh credentials; lacks explicit cross-account replacement. | Create fresh credentials and revoke only the previous session identified by existing credentials. |
| Logout | Requires JWT authorization; controller ignores the service result. Demo logout follows a separate path. | Identify sessions through refresh credentials, clear cookies consistently, and report revocation failures. |
| Password reset | Identity changes the password without explicitly revoking refresh sessions. | Commit password change and all-session revocation together. |
| Cookies | Lifetimes come from separate configuration; refresh replaces only the access cookie. | Set all three cookies from authoritative result expiries. |
| Tests | Existing controller, service, and EF InMemory coverage; no authentication lifecycle coverage. | Add policy, HTTP, migration, and real SQL Server concurrency tests. |

Primary implementation points are `AuthService`, `JwtTokenManager`, `AuthController`, `DemoAccount`, and `JenianAuthDbContext`.

**Verified baseline:** SDK 9.0.307, selected through `global.json`; solution build passes with zero warnings/errors; all 94 existing tests pass. Deployed configuration and SQL Server behavior remain unverified.

## 2. Architecture, persistence, and concurrency

### Application and Infrastructure responsibilities

- Put lifecycle decisions in an Application authentication-session service: session creation/replacement, rotation, duplicate handling, reuse, revocation, and deadline rules.
- Define Application abstractions for session persistence, authentication transactions, lifecycle time, and Identity operations.
- Keep `UserManager<ApplicationUser>`, EF entities, SQL locking, and database transactions in Infrastructure. Existing `AuthService` delegates lifecycle operations while retaining unrelated registration and Telegram behavior.
- Reduce `IJwtTokenManager` to credential generation and JWT signing. Remove its database mutation responsibilities and permissive device-or-token lookups.
- Register through existing DI extensions. Preserve Domain independence and propagate cancellation tokens.
- Use one internal cookie-result DTO containing access token, access expiry, refresh token, session deadline, and device ID. Persisted duplicate responses must not depend on a later Telegram lookup or regenerated JWT.

### Database model — FR-12, FR-13

Use `JenianAuthDbContext`, which already owns both Identity users and refresh credentials.

| Entity | Required state |
|---|---|
| `AuthSession` | ID, user FK, immutable device ID, creation time, session deadline, nullable revocation time and reason |
| `RefreshToken` | ID, session FK, raw token value, issuance time, nullable consumption time |
| Consumed-token result | Replacement refresh-token value, original access JWT, original access expiry, original session deadline |

Store the duplicate-result fields on the consumed token row. They are immutable after successful rotation.

- Keep 64-byte cryptographically random refresh tokens encoded as Base64.
- Bound token storage to 88 ASCII characters and use binary, case-sensitive comparison with a unique token index. Reject malformed credentials before lookup.
- Add a filtered unique index permitting one unconsumed token per session, plus indexes supporting user-session lookup and expiry/revocation eligibility.
- Use UTC `datetimeoffset` timestamps. Tokens inherit validity from their session; historical tokens must remain recognizable after later deadline extensions.
- Cascade user → sessions → token history, avoiding competing cascade paths.
- Retain all history while a session is active. Initially add no periodic regular-session purge: expired/revoked history is eligible for later cleanup. Adapt existing demo cleanup to the new relationships without changing its triggers or domain-data cleanup.

Create a migration under the existing **auth-context migration directory**, updating its snapshot. It clears pre-change refresh credentials and creates the new model; users and application data remain intact. Its rollback cannot restore invalidated sessions. No application-database migration is required.

### Transaction and locking strategy

Use explicit auth-database transactions with transaction-owned, exclusive SQL Server `sp_getapplock` locks keyed by user ID.

- All session writers participate: login, demo creation/ending, refresh, logout, password reset, and relevant cleanup.
- Cross-account replacement locks both users in deterministic order. Resolve candidate ownership first, acquire locks, then reload and validate authoritative state.
- Verify login passwords under the lock before issuing a session, preventing a password reset from completing between credential validation and session creation.
- Use read-committed transactions and a five-second application-lock timeout. Timeout/deadlock outcomes roll back and map to temporary failure; invalid lock invocation is a server error.
- Sample lifecycle time from SQL Server after acquiring locks. Record rotation time with the final state transition and commit immediately, without external calls or unrelated work between transition and commit.
- Consume the current token before inserting its successor within the same transaction, respecting the filtered unique index.
- Publish cookies only after commit. A lost committed response is recovered through the persisted consumed-token result.
- A reuse rejection must **commit its revocation before returning `401`**. Password-reset or session-creation failures roll back every related write.

This deliberately serializes lifecycle operations across one user’s devices, simplifying password-reset and revocation races. Different users proceed independently. It avoids process-local coordination and optimistic retry complexity. SQL Server releases transaction-owned application locks on commit or rollback; negative return codes require explicit handling. [Microsoft locking documentation](https://learn.microsoft.com/en-us/sql/relational-databases/system-stored-procedures/sp-getapplock-transact-sql?view=sql-server-ver17)

Use the same scoped auth context for Identity and session operations. The existing `IUnitOfWork` targets `JenianDbContext` and cannot provide password-reset atomicity. Multiple Identity saves remain enclosed by the outer auth transaction. [EF Core transaction documentation](https://learn.microsoft.com/en-us/ef/core/saving/transactions)

## 3. Lifecycle, HTTP contracts, and frontend dependencies

### Access-token lifecycle — FR-01

- Generate JWTs from one issuance instant, with an explicit expiry 15 minutes later; demo expiry is capped at the fixed demo deadline.
- Align returned access expiry and cookie expiry with the JWT’s serialized expiry.
- Set `ClockSkew = TimeSpan.Zero` and explicitly reject `now >= exp`, while retaining existing signature, issuer, audience, not-before, user-existence, and demo-status checks.
- Use the existing injectable `TimeProvider` for application validation and deterministic tests.
- Do not add regular-session, security-stamp, or revocation checks to access-JWT validation. Previously issued regular JWTs survive refresh-session revocation until their expiry.

The installed IdentityModel 8.0.1 validator compares expiry using `< now`; zero skew alone does not express the specification’s equality boundary. [Pinned validator source](https://raw.githubusercontent.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet/8.0.1/src/Microsoft.IdentityModel.Tokens/ValidatorUtilities.cs)

### Session transitions

| Operation | Planned behavior | Specification |
|---|---|---|
| Regular login | Verify credentials; retain a valid device ID or generate one; always generate fresh session/token values and a seven-day deadline. A matching previous credential identifies only its originating active session for immediate replacement. Invalid/missing previous credentials do not prevent login. Commit replacement and creation together. | FR-02 |
| Demo creation | Create the demo user and fresh session atomically, with a fixed deadline one hour from creation. Use the shared token policy and retain existing demo cleanup. | FR-01, FR-10 |
| Current-token refresh | Validate exact token/device association, user/demo state, session activity, and deadline. Consume the token, create its successor, persist the duplicate result, and extend regular expiry by seven days. Never extend demo expiry. | FR-03, FR-04, FR-07 |
| Consumed-token refresh | Check session validity first. At elapsed time `<20 seconds`, return that token’s original pair and expiries without writes. After A→B→C, duplicate A still returns B; B may rotate immediately. | FR-05 |
| Reuse | At elapsed time `>=20 seconds`, revoke only the originating active session and return `401`. Unknown tokens or mismatched devices never authorize revocation. | FR-06 |
| Logout | Resolve current or consumed credentials independently of JWT validity, including consumed tokens beyond grace. Revoke only the identified active session. Missing, expired, revoked, or invalid credentials are successful no-ops. | FR-08 |
| Password reset | Under the user lock and one auth transaction, validate/reset through Identity and revoke all existing refresh sessions. Any failure rolls back both operations; clear tracked failed state before reuse. | FR-09 |
| Demo ending/switching | Credential-identified demo logout or successful regular login marks the demo pending deletion, forces expiry, and revokes its refresh sessions atomically. Failed login leaves it unchanged. | FR-02, FR-10 |

Every refresh rechecks revocation and expiry after acquiring its lock. Grace cannot resurrect a session. Refresh credentials returned by an earlier operation remain unusable once a competing revocation commits. Responses already in transit require frontend handling.

### HTTP and internal contracts — FR-08, FR-11

Preserve route names, request bodies, JWT claims, and success conventions.

| Route | Success | Failure behavior |
|---|---|---|
| `POST /api/Auth/login` | `204`; fresh cookie set | Existing invalid-login `401`; failed operation preserves previous session state |
| `POST /api/Auth/demo-login` | `204`; fresh cookie set | Preserve existing validation convention |
| `POST /api/Auth/refresh-token` | `204`; complete replacement cookie set | Credential/reuse rejection `401`; dependency failure `503`; unexpected error `500` |
| `DELETE /api/Auth/logout` | `204`; clear cookies | Revocation dependency outage `503`, still clear cookies |
| `DELETE /api/Auth/demo-logout` | Same credential-driven logout behavior | Preserve route as a compatible entry point; JWT not required |
| `POST /api/Auth/reset-password` | Existing `200` envelope | Existing validation `400`; operational failures `503`/`500`, with rollback |

- Remove JWT authorization from both logout routes. Derive ownership from stored credentials, never a supplied user ID or an unvalidated JWT.
- Add optional failure classification to `ServiceResult<T>` for credential rejection, dependency unavailability, and unexpected failure. Map authentication errors to the existing `ApiResponse<object>.Fail` envelope without changing other endpoints.
- Classify SQL connectivity failures, timeouts, and deadlocks as temporary; do not label every database exception temporary.
- Refresh failures emit no authentication-cookie changes. Logout always schedules cookie deletion, including on operational errors.
- Centralize cookie writing/deletion: `HttpOnly`, `Secure`, `SameSite=Lax`, `Path=/`, existing names and host scope. Access expiry equals JWT expiry; refresh and device expiry equal the returned session deadline.
- Duplicate cookies use stored absolute expiries, without recomputing lifetimes. Stop using `AuthCookies` duration values as independent expiry authorities; remove that obsolete configuration and update documentation/deployment references together.
- Keep credential-bearing responses non-cacheable. Sanitize authentication exception logging so SQL errors, entities, and diagnostics cannot expose tokens or cookies.

### Frontend dependencies — separate implementation, required before release

The inspected Next.js repository is `D:\projects\Jenian\jenian-client`.

| Frontend integration point | Required follow-up |
|---|---|
| Refresh BFF route and refresh loading page | Preserve cookies and retryable status on `500`/`503`; direct users to sign-in on authentication rejection, rather than treating every failure as expiry. |
| Shared `lib/auth/aspnet.ts` helper | Stop converting every refresh failure to `401`; carry the complete replacement cookie set through retries and browser responses. |
| Logout server service and BFF route | Call logout directly with cookies, without refreshing first or requiring local JWT validation; forward backend `503` and cookie clearing instead of always returning `204`. |
| Login/demo routes and cookie utilities | Forward all cookies and backend expiry/protection attributes; forward existing credentials for account switching. |
| Session coordination | Share refresh results per session across callers, tabs, and Next.js instances; prevent delayed refresh/login/logout responses from overwriting or clearing newer credentials. |
| Return/inactivity behavior | Perform a successful refresh when needed on return; ordinary API activity does not extend the seven-day deadline. |
| Authentication logging | Remove the existing logout log of the session object, which includes the access token. |

No new browser-visible session identifier or rotation header is introduced here. The exact frontend coordination and stale-response mechanism remains deferred by the specification; it requires a separate frontend design and implementation before rollout.

## 4. Testing and verification

Keep focused policy/controller tests in the existing xUnit project. Add a separate `tests/Jenian.Auth.IntegrationTests` project for SQL Server and HTTP-host integration, using matching .NET/EF versions.

Use the selected **disposable SQL Server container in CI**, with a configurable local test-only connection. Integration checks must fail when their required database is unavailable, rather than silently pass or skip. Isolate test databases and replace external integrations/workers in test hosts.

| Verification group | Required scenarios | Acceptance coverage |
|---|---|---|
| JWTs and cookies | Regular/demo lifetimes; before/at/after expiry; signature, issuer, audience, not-before, user/demo checks; exact cookie expiries/protections; regular JWT survival after revocation | AC-01, AC-05, AC-15, AC-23 |
| Login and ownership | Fresh credentials; same-account/cross-account replacement; retained device; missing/unknown/mismatched previous credentials; failed-login rollback; demo transition | AC-02–04, AC-16 |
| Rotation and history | Concurrent A refreshes; A→B→C; grace boundaries; unchanged duplicate expiries; immediate B rotation; history after sliding extensions; expired/revoked session precedence | AC-06–10, AC-19 |
| Logout and reset | Expired/missing JWT; current/consumed credentials beyond grace; invalid no-op; old-session isolation; outage clearing; password/reset revocation fault injection | AC-11–14 |
| Failures and recovery | `401`/`503`/`500` mapping; no refresh cookie changes on server failure; failed rotation rollback; committed-but-lost response recovery | AC-17–18 |
| SQL concurrency | Independent contexts and two API hosts sharing one database; host restart; refresh versus every revocation path; competing revocations; lock failures; another user/session remains usable | AC-21–22 |
| Migration | Upgrade a seeded pre-change database; reject all legacy refresh credentials; preserve users/data and existing access-JWT validation; fresh login succeeds | AC-20 |

Use injected clocks for exact boundaries and synchronization barriers for race tests. SQL tests must inspect persisted state and attempt subsequent refresh, rather than infer correctness from HTTP responses alone.

Run restore, solution build, the existing suite, and the new integration suite. Make both test suites prerequisites to image publishing/deployment. Record frontend end-to-end verification separately: multi-tab refresh, delayed responses, account switching, logout outage, and return within/after seven days.

## 5. Implementation order, release risks, and defaults

1. **Contracts and policy:** introduce lifecycle abstractions, cookie-result DTO, typed failures, and deterministic clock tests.
2. **Persistence:** implement the auth schema/migration, locking and transaction adapter, Identity gateway, and SQL fixtures.
3. **Core lifecycle:** implement fresh session creation, rotation snapshots, duplicate handling, reuse, expiry, and shared-state tests.
4. **Revocation paths:** integrate login replacement, credential-based logout, atomic password reset, demo transitions, and cleanup adaptation.
5. **HTTP integration:** update JWT validation, cookie handling, status mapping, and remove obsolete lifetime configuration.
6. **Verification:** complete SQL race/failure/migration checks and add CI gates; update affected authentication documentation.
7. **Release preparation:** complete the separately owned frontend dependencies, validate synchronized clocks and shared database/signing configuration, and rehearse on disposable databases.
8. **Authorized rollout:** drain old API instances and in-flight authentication requests; apply the auth migration once; start only the new backend version with the compatible frontend. Verify fresh login, cross-instance refresh, duplicate recovery, logout, and reset before restoring normal traffic.

**Release and security constraints:**

- Do not run old and new authentication implementations concurrently against the changed schema.
- Migration execution and deployment require separate authorization. Existing deployment automation must not publish this breaking transition before its frontend and migration gates are satisfied.
- All previous refresh sessions are intentionally invalidated. Existing regular access JWTs may continue until their original expiry.
- Prefer roll-forward recovery. Application rollback alone is incompatible with the new schema; any database downgrade must remain session-invalidating.
- Retain the specification’s accepted risks: raw credential storage, replacement recovery during grace, legitimate late retries causing revocation, surviving access JWTs, and potentially unbounded active-session history.
- Observe sanitized rotation, duplicate, reuse, revocation, lock-failure, and `503` counts without logging credentials. No new performance target or cleanup schedule is assumed.
- Preserve registration invite gating, rate limiting, ownership enforcement, password-reset delivery behavior, and unrelated business/security rules.
