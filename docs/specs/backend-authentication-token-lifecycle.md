# Backend Authentication and Token Lifecycle

Status: Approved
File: `docs/specs/backend-authentication-token-lifecycle.md`

## 1. Problem and goals

Improve authentication reliability and limit continued use of stolen refresh tokens while keeping active users signed in.

This specification covers backend behavior and the token contract needed by the frontend. Requirements come from the authentication clarification conversation and subsequent review of section 9. Repository observations describe existing behavior, not desired requirements.

Goals:

- Issue access tokens with a 15-minute lifetime.
- Rotate refresh tokens and detect reuse.
- Support concurrent refresh requests and lost-response retries.
- Expire regular sessions after seven days without a successful refresh.
- Preserve the fixed one-hour demo limit.
- Support reliable logout, account switching, and session revocation after password reset.
- Preserve consistent behavior across API instances and restarts.

## 2. Existing behavior and evidence

| Area | Observed behavior | Repository evidence |
|---|---|---|
| Access tokens | Regular login and refresh issue 30-minute JWTs. | `src/Jenian.Infrastructure/Identity/AuthService.cs`: `LoginAsync`, `RefreshTokenAsync` |
| Refresh | Reuses the supplied token and extends database expiry by seven days. | `src/Jenian.Infrastructure/Services/Auth/JwtTokenManager.cs`: `UpdateDeviceAuthInfoAsync` |
| Storage | Stores refresh-token values directly, associated with a user and device ID. | `src/Jenian.Infrastructure/Identity/RefreshToken.cs` |
| Cookies | Refresh updates only the access-token cookie. Login cookie lifetimes use separate configuration. | `src/Jenian.API/Controllers/AuthController.cs`: `Login`, `RefreshToken` |
| Logout | Requires JWT authorization and revokes matching refresh credentials. | `src/Jenian.API/Controllers/AuthController.cs`: `Logout` |
| Password reset | Resets the password without explicitly revoking refresh sessions. | `src/Jenian.Infrastructure/Identity/AuthService.cs`: `ResetPasswordAsync` |
| Demo sessions | Have a one-hour deadline. Demo logout marks the account pending deletion and forces expiry. | `src/Jenian.Infrastructure/Services/Demo/DemoAccount.cs` |
| JWT validation | Validates signature, issuer, audience, lifetime, user existence, and demo status. No explicit zero clock-skew setting exists. | `src/Jenian.API/Configurations/JwtBearerConfigurationOptions.cs` |

The accessible Next.js frontend was also inspected during requirements clarification. It participates in JWT verification, refresh, and cookie forwarding. Its refresh route currently clears cookies on temporary failures as well as authentication failures.

These findings are based on source inspection. Deployed configuration, production behavior, and SQL Server concurrency behavior have not been verified. Existing tests do not establish the new authentication behavior.

## 3. Terms

- **Session:** one authenticated login associated with a user and browser device ID, including its refresh-token rotation history.
- **Current refresh token:** the token eligible to perform the next rotation.
- **Consumed refresh token:** a token already exchanged for a replacement.
- **Session deadline:** the time at which refresh access expires.
- **Grace period:** the interval of less than 20 seconds beginning when rotation successfully takes effect.
- **Device:** the browser identity represented by the `deviceId` cookie, not a verified physical device.
- **Duplicate result:** the original access token, replacement refresh token, and expiry values returned by a particular rotation.

## 4. Functional requirements

### FR-01 — Access-token lifetime and validation

New regular access tokens shall expire 15 minutes after issuance.

JWT validation shall use zero clock-skew allowance and reject tokens at or after their expiry.

Logout, refresh-session revocation, login replacement, and password reset shall not introduce immediate regular access-token revocation.

Existing signature, issuer, audience, user-existence, and demo-account checks shall remain. Demo access tokens shall expire at the earlier of:

- Fifteen minutes after issuance.
- The demo account’s fixed deadline.

Ending a demo account shall continue to cause its access tokens to be rejected through existing account-status validation.

### FR-02 — Login, device identity, and session replacement

Successful login shall issue a fresh session, access token, and refresh token. A regular session’s deadline shall be seven days from login.

The existing device ID shall be retained when available. A new browser device ID shall be established when necessary.

When an existing refresh credential and matching device ID identify the browser’s previous active session, successful login shall revoke that session’s refresh access. This applies to both:

- Signing into the same account again.
- Switching from account A to account B.

Account B’s new session shall use the existing device ID. Other sessions shall remain active.

The device ID alone shall not authorize revoking another session. If the previous refresh credential is missing or unrecognized, login may succeed, but that previous session shall remain unchanged.

Failed login shall leave existing sessions unchanged.

Login replacement shall invalidate the previous session’s refresh credentials without rotation grace. Its old tokens shall not revoke the newly created session.

### FR-03 — Refresh validation

Refresh shall validate the refresh credential, supplied device ID, and their association with a stored session.

The backend shall derive the user identity from validated stored session information. A device ID alone shall not authorize refresh.

Invalid, mismatched, expired, or revoked credentials shall not issue tokens or extend a deadline.

### FR-04 — Rotation and sliding expiry

A successful refresh using the current token shall:

- Consume that token.
- Issue a fresh replacement refresh token.
- Issue an access token under FR-01.
- Set a regular session deadline seven days from the successful refresh.
- Return cookies reflecting the replacement credentials and their expiry values.

Regular sessions shall have no absolute maximum lifetime while successful refreshes continue within each seven-day window.

Ordinary authenticated API requests alone shall not extend the deadline.

### FR-05 — Duplicate refresh handling

A request using a consumed token less than 20 seconds after its rotation shall return that rotation’s exact duplicate result:

- The same access token.
- The same replacement refresh token.
- The same access-token expiry.
- The same refresh/session deadline.

Duplicate handling shall not create another token pair, extend any expiry, or restart grace.

Concurrent requests consuming the same token shall produce one replacement and receive the same result.

Each consumed token shall retain its own original duplicate result. If A rotates to B and B subsequently rotates to C, a duplicate A request within A’s grace shall return A’s original result containing B, not C.

The backend shall not impose an additional 20-second hold on B’s eligibility to rotate.

Grace shall never override session expiry or revocation.

### FR-06 — Reuse after grace

Presentation of a recognized consumed token with its matching device ID at or after 20 seconds from rotation shall revoke refresh access for its originating session and return `401`.

This applies even when the request is a legitimate delayed retry.

Other sessions shall remain active. Already issued regular access tokens shall not be immediately invalidated.

Unknown tokens or a device ID alone shall not cause revocation of an unrelated session.

### FR-07 — Expiry

At or after a session’s deadline, refresh shall fail with `401` and require a fresh sign-in.

Grace shall not revive an expired session.

For example, a demo rotation ten seconds before the demo deadline permits duplicate handling only until that deadline.

### FR-08 — Logout

Logout shall work without a valid access JWT.

A recognized current or previously consumed refresh token, together with its matching device ID, may identify its originating active session for logout. Consumed tokens shall remain eligible for this identification after their refresh grace ends.

Logout shall revoke the identified session’s refresh access and clear browser authentication cookies.

A token from an older session shall not revoke a replacement session created by a later login.

Missing, invalid, expired, or already revoked credentials shall still permit cookie clearing and a successful logout response, without modifying another session.

If a dependency outage prevents server-side revocation:

- Clear browser authentication cookies.
- Return `503`.
- Do not report that server-side revocation succeeded.

In that failure case, the server-side session may remain usable by someone possessing its credentials.

Existing demo logout behavior that ends the demo account shall remain.

### FR-09 — Password reset

Password change and revocation of all refresh sessions belonging to the user shall succeed or fail together.

Success shall be reported only when:

- The password has changed.
- All of that user’s existing refresh sessions have been revoked.

If either operation fails, neither change shall persist.

Already issued regular access tokens shall remain subject to their expiry and existing validation checks.

### FR-10 — Demo sessions and account switching

Demo sessions shall share rotation, duplicate handling, reuse detection, device association, and logout credential handling with regular sessions.

Their deadline shall remain fixed at one hour from demo creation. Refresh shall not extend it.

When a demo user successfully signs into a regular account, and the existing refresh credential and device ID identify the demo session, the demo account shall also be ended:

- Mark it pending deletion.
- Force its expiry.
- Revoke its refresh access.
- Preserve existing cleanup behavior.

Failed login shall leave the demo account unchanged.

Expired and pending-deletion demo accounts shall remain rejected on refresh and authenticated requests.

### FR-11 — Refresh failures

Refresh shall distinguish failures as follows:

| Condition | Status | Cookie and session behavior |
|---|---|---|
| Invalid, expired, mismatched, or revoked credentials | `401` | No tokens issued; sign-in required |
| Consumed-token reuse at or after grace | `401` | Originating session’s refresh access revoked |
| Temporary dependency outage | `503` | Preserve authentication cookies; do not revoke solely because of the outage |
| Unexpected server error | `500` | Preserve authentication cookies; do not revoke solely because of the error |

A failed rotation shall not leave partially applied token state.

If rotation commits but its response is lost, a retry within grace shall recover the original duplicate result.

The logout cookie-clearing behavior in FR-08 is an explicit exception to preserving cookies during a dependency outage.

### FR-12 — Storage, history, and release transition

Refresh-token values shall continue to be stored directly. Hashing is not part of this change.

Consumed-token history shall remain available while its session remains active, supporting duplicate responses, reuse detection, and logout identification. Historical records shall become eligible for cleanup after session expiry or revocation.

A one-time database migration shall invalidate all pre-change refresh sessions. Users shall sign in again.

Previously issued access JWTs may remain usable until their original expiry, subject to existing validation.

Applying the migration to a deployed database requires separate task authorization. Rolling back the application shall not be expected to restore invalidated sessions.

### FR-13 — Shared state and concurrency

Authoritative rotation, duplicate-result, session-deadline, and revocation state shall be shared through SQL Server.

Behavior shall remain consistent across API instances and restarts. If one instance rotates A to B, another shall return the same duplicate result during grace.

Rotation and revocation shall preserve consistent state under concurrency, including refresh racing with:

- Logout.
- Login replacement.
- Password reset.
- Reuse-triggered revocation.

An overlapping refresh shall not leave usable refresh credentials for a session whose revocation has completed. Grace shall not resurrect it.

Responses already in transit cannot be recalled; frontend handling remains necessary.

## 5. Non-functional requirements and constraints

- Use validated credentials and stored ownership relationships for security decisions.
- Never log tokens, cookies, passwords, or credentials.
- Preserve registration invite gating, existing rate limiting, ownership checks, and unrelated security behavior.
- Preserve `HttpOnly`, `Secure`, and `SameSite=Lax` cookie protections.
- Refresh and device-cookie expiry shall support the session deadline. Access-cookie expiry shall reflect JWT expiry.
- Duplicate responses shall preserve original cookie expiry values rather than extending them from the retry time.
- Preserve existing routes and response conventions except where this specification explicitly requires changes.
- Follow repository architecture, dependency-injection, and coding guidelines.
- Verify concurrency and atomic behavior against SQL Server. In-memory tests alone do not establish correctness.
- Zero clock-skew allowance requires accurately synchronized server clocks.
- No new throughput, latency, availability, or cleanup-frequency targets have been agreed.

Accepted risks:

- Direct token storage exposes usable refresh credentials if the database is compromised.
- A stolen consumed token can recover its replacement during grace.
- A legitimate retry at or after 20 seconds can revoke its session.
- Regular access tokens survive refresh-session revocation until expiry.
- An old recognized token can be used to force logout of its originating session.
- Continuously active sessions can accumulate token history indefinitely.
- Logout during an outage may clear local credentials without revoking copied credentials.
- Delayed responses may contain older tokens; frontend coordination and stale-response handling are required.

## 6. User stories

| Actor | Need | Value |
|---|---|---|
| Returning user | Extend a session through successful refresh within seven days | Avoid unnecessary sign-ins |
| User with concurrent requests | Share a refresh result and recover lost responses during grace | Avoid accidental session loss |
| Signing-out user | End local access even if the access JWT expired or a dependency is unavailable | Leave the browser signed out |
| Account-switching user | Replace the identified browser session while retaining its device ID | Switch accounts consistently |
| Account owner resetting a password | Change the password and revoke all refresh sessions together | Recover control without partial completion |
| Demo visitor | Use reliable token handling within one hour | Try the app without extending demo access |
| Demo user signing into a regular account | End the identified demo session | Complete the transition to a regular account |

## 7. Acceptance criteria

| ID | Requirements | Observable outcome |
|---|---|---|
| AC-01 | FR-01 | Regular JWT expiry is 15 minutes after issuance. Demo expiry is capped at the demo deadline. JWTs are rejected at expiry with zero clock skew. |
| AC-02 | FR-02 | Successful login issues fresh credentials and a seven-day regular deadline. Failed login leaves existing sessions unchanged. |
| AC-03 | FR-02 | An existing refresh credential and matching device ID identify the session replaced on login, including cross-account login. The new session retains the device ID; other sessions remain active. |
| AC-04 | FR-02, FR-03 | Device ID alone cannot authorize refresh or revocation of the previous session. Missing or unrecognized previous credentials do not prevent a valid new login. |
| AC-05 | FR-04 | Refresh at time T rotates the current token and sets a regular deadline of T plus seven days. Returned cookies reflect the new credentials and expiry values. |
| AC-06 | FR-05 | Concurrent refresh requests using one current token receive the same access token, replacement refresh token, and expiry values. |
| AC-07 | FR-05 | Duplicate handling at less than 20 seconds does not extend expiry, restart grace, or create another pair. |
| AC-08 | FR-05 | After A → B → C, a duplicate A request within A’s grace returns the original pair containing B and its original expiry values. |
| AC-09 | FR-06 | Matching consumed-token reuse at exactly 20 seconds or later revokes only the originating session’s refresh access and returns `401`. |
| AC-10 | FR-07 | Refresh at or after session expiry fails, including requests otherwise eligible for grace. |
| AC-11 | FR-08 | Logout with an expired access JWT and a recognized current or consumed refresh token plus matching device ID revokes the originating session and clears cookies. |
| AC-12 | FR-08 | Missing, invalid, expired, or revoked logout credentials still result in cookie clearing and successful logout without affecting another session. An old session’s token cannot revoke a replacement session. |
| AC-13 | FR-08 | A logout dependency outage returns `503` and clears browser authentication cookies without claiming successful server-side revocation. |
| AC-14 | FR-09 | Password reset success changes the password and revokes all existing refresh sessions. Failure of either operation leaves both unchanged. |
| AC-15 | FR-10 | Demo refresh never extends the fixed one-hour deadline. Ending the account causes demo access and refresh requests to be rejected. |
| AC-16 | FR-02, FR-10 | Successful regular login from an identified demo session ends that demo account, preserves cleanup behavior, and retains the device ID. Failed login leaves the demo unchanged. |
| AC-17 | FR-11 | Refresh dependency outages return `503`; unexpected errors return `500`. Both preserve cookies and do not themselves revoke sessions. Rejected credentials return `401`. |
| AC-18 | FR-05, FR-11 | A committed rotation whose response is lost is recoverable with its original result during grace. A failed rotation leaves no partial token state. |
| AC-19 | FR-12 | Consumed-token history remains usable throughout an active session, including after later rotations and deadline extensions. Cleanup eligibility begins after expiry or revocation. |
| AC-20 | FR-12 | The rollout migration invalidates pre-change refresh sessions. New login establishes a session under the new rules. |
| AC-21 | FR-13 | Requests routed to different API instances or processed after a restart observe the same rotation, duplicate result, deadline, and revocation state. |
| AC-22 | FR-13 | Refresh racing with logout, login replacement, password reset, or reuse-triggered revocation cannot leave usable refresh credentials for a revoked session. |
| AC-23 | FR-01 | Refresh-session revocation does not introduce immediate regular access-token invalidation. Existing user-existence and demo checks remain enforced. |

Boundary checks shall include immediately before, exactly at, and immediately after grace, JWT expiry, and session deadlines.

SQL Server integration checks shall cover concurrent rotations, atomic password reset and revocation, competing revocations, and state shared across separate API instances.

## 8. Out of scope

- Frontend implementation.
- Immediate revocation or denylisting of regular access JWTs.
- Refresh-token hashing.
- New MFA, social login, session-management UI, or device-verification features.
- Redesigning registration, invitation gating, password-reset delivery, or demo cleanup.
- Application implementation, detailed schema design, migration execution, or deployment execution as part of this specification task.

The agreed migration and shared SQL Server state are requirements. Their implementation details belong to implementation planning.

## 9. Resolved decisions and deferred work

All backend product questions identified during the requirements review are resolved.

### Resolved decisions

- Duplicate requests receive their rotation’s original token pair and expiry values, even after successive rotations.
- Recognized consumed tokens can identify their originating active session for logout after grace.
- Cross-account replacement requires the previous refresh credential and matching device ID; the new account retains that device ID.
- Grace ends at exactly 20 seconds.
- JWT validation uses zero clock skew.
- Refresh distinguishes `401`, `503`, and `500`.
- Logout during a dependency outage clears cookies and returns `503`.
- Password change and refresh-session revocation succeed or fail together.
- Successful regular login from an identified demo session ends that demo account.
- Active-session token history is retained.
- A one-time migration invalidates existing refresh sessions.
- SQL Server provides shared authoritative state across API instances and restarts.

### Deferred frontend work

The frontend shall later:

- Coordinate refresh operations per session so concurrent callers share one result, including when Next.js runs on multiple instances.
- Persist and forward the complete replacement cookie set.
- Prevent stale responses from overwriting or clearing newer session credentials.
- Trigger successful refresh on return when needed to implement the agreed inactivity behavior.
- Distinguish authentication failures from temporary server failures.
- Preserve refresh cookies on `500` and `503`, while forwarding logout cookie clearing on `503`.
- Direct users to sign in after session expiry or reuse-triggered revocation.

The exact stale-response mechanism and frontend coordination design remain deferred. Backend grace handling does not replace those requirements.

### Deferred implementation and operational details

- Schema, locking, transaction, and cleanup implementation.
- Cleanup frequency after session expiry or revocation.
- Detailed error messages and response-envelope mapping.
- SQL Server integration-test environment and deployment verification procedure.
- Migration scheduling, release sequencing, and rollback procedure.

These are implementation details or explicitly deferred frontend work, not unresolved backend lifecycle policy.
