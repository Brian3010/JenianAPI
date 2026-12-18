using Jenian.Auth.IntegrationTests.Fixtures;
using Jenian.Infrastructure.Identity;
using Jenian.Infrastructure.Persistence.Auth;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Jenian.Auth.IntegrationTests.Schema
{
  public sealed class AuthSessionConstraintTests : IClassFixture<SqlServerDatabaseFixture>
  {
    private readonly SqlServerDatabaseFixture _databaseFixture;

    public AuthSessionConstraintTests(SqlServerDatabaseFixture databaseFixture) {
      _databaseFixture = databaseFixture;
    }

    [Fact]
    public async Task SaveChangesAsync_TokenValues_CompareCaseSensitivelyAndRejectExactDuplicates() {
      // Arrange: the fixture migrates a fresh SQL Server database.
      string userId = Guid.NewGuid().ToString();
      DateTimeOffset now = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
      AuthSession firstSession = CreateSession(userId, now);
      AuthSession secondSession = CreateSession(userId, now);
      AuthSession thirdSession = CreateSession(userId, now);
      string upperToken = Convert.ToBase64String(new byte[64]);
      string lowerToken = "a" + upperToken[1..];
      RefreshTokenHistoryEntry first = CreateToken(firstSession.Id, upperToken, now);
      RefreshTokenHistoryEntry second = CreateToken(secondSession.Id, lowerToken, now);

      // Act: store both case variants under different sessions.
      await using (JenianAuthDbContext write = _databaseFixture.CreateAuthDbContext()) {
        write.Users.Add(new ApplicationUser { Id = userId, UserName = $"constraint-{userId}" });
        write.Set<AuthSession>().AddRange(firstSession, secondSession, thirdSession);
        write.Set<RefreshTokenHistoryEntry>().AddRange(first, second);
        await write.SaveChangesAsync();
      }

      // Assert: SQL comparison finds only the row with the matching case.
      await using (JenianAuthDbContext read = _databaseFixture.CreateAuthDbContext()) {
        Assert.Equal(first.Id, (await read.Set<RefreshTokenHistoryEntry>()
          .SingleAsync(row => row.Token == upperToken)).Id);
        Assert.Equal(second.Id, (await read.Set<RefreshTokenHistoryEntry>()
          .SingleAsync(row => row.Token == lowerToken)).Id);
      }

      // An exact duplicate must fail even when its session ID is different.
      await using (JenianAuthDbContext write = _databaseFixture.CreateAuthDbContext()) {
        write.Set<RefreshTokenHistoryEntry>().Add(CreateToken(thirdSession.Id, upperToken, now));
        DbUpdateException error = await Assert.ThrowsAsync<DbUpdateException>(() => write.SaveChangesAsync());
        SqlException sqlError = Assert.IsType<SqlException>(error.InnerException);
        Assert.Contains(sqlError.Number, new[] { 2601, 2627 });
      }

      // A rejected insert must leave the original rows intact.
      await using JenianAuthDbContext verify = _databaseFixture.CreateAuthDbContext();
      Assert.Equal(2, await verify.Set<RefreshTokenHistoryEntry>()
        .CountAsync(row => row.SessionId == firstSession.Id || row.SessionId == secondSession.Id));
      Assert.False(await verify.Set<RefreshTokenHistoryEntry>().AnyAsync(row => row.SessionId == thirdSession.Id));
    }

    [Fact]
    public async Task SaveChangesAsync_SessionWithCurrentToken_AllowsHistoryButRejectsSecondCurrentToken() {
      // Arrange: one consumed token and its current successor.
      string userId = Guid.NewGuid().ToString();
      DateTimeOffset now = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
      AuthSession session = CreateSession(userId, now);
      RefreshTokenHistoryEntry previous = CreateToken(session.Id, TestTokenValue(1), now.AddMinutes(-1));
      RefreshTokenHistoryEntry current = CreateToken(session.Id, TestTokenValue(2), now);
      RefreshTokenHistoryEntry next = CreateToken(session.Id, TestTokenValue(3), now.AddMinutes(1));
      previous.ConsumedAtUtc = now;
      previous.ReplacementRefreshToken = current.Token;
      previous.OriginalAccessToken = "previous-access-result";
      previous.OriginalAccessTokenExpiresAtUtc = now.AddMinutes(15);
      previous.OriginalSessionDeadlineUtc = session.SessionDeadlineUtc;

      await using (JenianAuthDbContext write = _databaseFixture.CreateAuthDbContext()) {
        write.Users.Add(new ApplicationUser { Id = userId, UserName = $"constraint-{userId}" });
        write.Set<AuthSession>().Add(session);
        write.Set<RefreshTokenHistoryEntry>().AddRange(previous, current);
        await write.SaveChangesAsync();
      }

      // A different token value cannot be another current token in this session.
      await using (JenianAuthDbContext write = _databaseFixture.CreateAuthDbContext()) {
        write.Set<RefreshTokenHistoryEntry>().Add(next);
        DbUpdateException error = await Assert.ThrowsAsync<DbUpdateException>(() => write.SaveChangesAsync());
        SqlException sqlError = Assert.IsType<SqlException>(error.InnerException);
        Assert.Contains(sqlError.Number, new[] { 2601, 2627 });
      }

      // Once the current token is consumed, the index allows a successor.
      await using (JenianAuthDbContext write = _databaseFixture.CreateAuthDbContext()) {
        RefreshTokenHistoryEntry storedCurrent = await write.Set<RefreshTokenHistoryEntry>()
          .SingleAsync(row => row.Id == current.Id);
        storedCurrent.ConsumedAtUtc = now.AddMinutes(1);
        storedCurrent.ReplacementRefreshToken = next.Token;
        storedCurrent.OriginalAccessToken = "next-access-result";
        storedCurrent.OriginalAccessTokenExpiresAtUtc = now.AddMinutes(16);
        storedCurrent.OriginalSessionDeadlineUtc = session.SessionDeadlineUtc.AddMinutes(1);
        AuthSession storedSession = await write.Set<AuthSession>().SingleAsync(row => row.Id == session.Id);
        storedSession.SessionDeadlineUtc = session.SessionDeadlineUtc.AddMinutes(1);
        await write.SaveChangesAsync();

        write.Set<RefreshTokenHistoryEntry>().Add(next);
        await write.SaveChangesAsync();
      }

      // Assert: two consumed rows and one current row survive in the same session.
      await using JenianAuthDbContext read = _databaseFixture.CreateAuthDbContext();
      List<RefreshTokenHistoryEntry> history = await read.Set<RefreshTokenHistoryEntry>()
        .Where(row => row.SessionId == session.Id).ToListAsync();
      Assert.Equal(3, history.Count);
      Assert.Equal(next.Id, Assert.Single(history, row => row.ConsumedAtUtc is null).Id);
      RefreshTokenHistoryEntry storedPrevious = Assert.Single(history, row => row.Id == previous.Id);
      Assert.Equal(now, storedPrevious.ConsumedAtUtc);
      Assert.True(storedPrevious.ReplacementRefreshToken == previous.ReplacementRefreshToken);
      Assert.True(storedPrevious.OriginalAccessToken == previous.OriginalAccessToken);
      Assert.Equal(previous.OriginalAccessTokenExpiresAtUtc, storedPrevious.OriginalAccessTokenExpiresAtUtc);
      Assert.Equal(previous.OriginalSessionDeadlineUtc, storedPrevious.OriginalSessionDeadlineUtc);
      Assert.Equal(session.SessionDeadlineUtc.AddMinutes(1),
        (await read.Set<AuthSession>().SingleAsync(row => row.Id == session.Id)).SessionDeadlineUtc);
    }

    [Fact]
    public async Task ExecuteDeleteAsync_SessionAndUser_CascadeToOwnedHistoryOnly() {
      // Arrange: two sessions belonging to one user and an unrelated user's session.
      string userId = Guid.NewGuid().ToString();
      string otherUserId = Guid.NewGuid().ToString();
      DateTimeOffset now = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
      AuthSession first = CreateSession(userId, now);
      AuthSession second = CreateSession(userId, now);
      AuthSession other = CreateSession(otherUserId, now);
      RefreshTokenHistoryEntry current = CreateToken(first.Id, TestTokenValue(4), now);
      RefreshTokenHistoryEntry consumed = CreateToken(first.Id, TestTokenValue(5), now.AddMinutes(-1));
      consumed.ConsumedAtUtc = now;
      consumed.ReplacementRefreshToken = current.Token;
      consumed.OriginalAccessToken = "cascade-access-result";
      consumed.OriginalAccessTokenExpiresAtUtc = now.AddMinutes(15);
      consumed.OriginalSessionDeadlineUtc = first.SessionDeadlineUtc;

      await using (JenianAuthDbContext write = _databaseFixture.CreateAuthDbContext()) {
        write.Users.AddRange(
          new ApplicationUser { Id = userId, UserName = $"cascade-{userId}" },
          new ApplicationUser { Id = otherUserId, UserName = $"cascade-{otherUserId}" });
        write.Set<AuthSession>().AddRange(first, second, other);
        write.Set<RefreshTokenHistoryEntry>().AddRange(current, consumed,
          CreateToken(second.Id, TestTokenValue(6), now), CreateToken(other.Id, TestTokenValue(7), now));
        await write.SaveChangesAsync();
      }

      // ExecuteDeleteAsync sends a SQL delete directly, so SQL Server performs the cascade.
      await using (JenianAuthDbContext write = _databaseFixture.CreateAuthDbContext()) {
        Assert.Equal(1, await write.Set<AuthSession>().Where(row => row.Id == first.Id).ExecuteDeleteAsync());
        Assert.False(await write.Set<RefreshTokenHistoryEntry>().AnyAsync(row => row.SessionId == first.Id));
        Assert.True(await write.Users.AnyAsync(row => row.Id == userId));
        Assert.True(await write.Set<RefreshTokenHistoryEntry>().AnyAsync(row => row.SessionId == second.Id));

        Assert.Equal(1, await write.Users.Where(row => row.Id == userId).ExecuteDeleteAsync());
      }

      // Deleting the user cascades to remaining owned sessions and their tokens.
      await using JenianAuthDbContext read = _databaseFixture.CreateAuthDbContext();
      Assert.False(await read.Set<AuthSession>().AnyAsync(row => row.UserId == userId));
      Assert.False(await read.Set<RefreshTokenHistoryEntry>()
        .AnyAsync(row => row.SessionId == first.Id || row.SessionId == second.Id));
      Assert.True(await read.Users.AnyAsync(row => row.Id == otherUserId));
      Assert.True(await read.Set<AuthSession>().AnyAsync(row => row.Id == other.Id));
      Assert.True(await read.Set<RefreshTokenHistoryEntry>().AnyAsync(row => row.SessionId == other.Id));
    }

    private static string TestTokenValue(byte value) => Convert.ToBase64String(Enumerable.Repeat(value, 64).ToArray());

    private static AuthSession CreateSession(string userId, DateTimeOffset now) => new() {
      Id = Guid.NewGuid(),
      UserId = userId,
      DeviceId = Guid.NewGuid(),
      CreatedAtUtc = now,
      SessionDeadlineUtc = now.AddDays(7)
    };

    private static RefreshTokenHistoryEntry CreateToken(Guid sessionId, string token, DateTimeOffset now) => new() {
      Id = Guid.NewGuid(),
      SessionId = sessionId,
      Token = token,
      IssuedAtUtc = now
    };
  }
}