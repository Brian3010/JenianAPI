using Jenian.Auth.IntegrationTests.Fixtures;
using Jenian.Domain.Entities;
using Jenian.Infrastructure.Identity;
using Jenian.Infrastructure.Persistence.App;
using Jenian.Infrastructure.Persistence.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Jenian.Auth.IntegrationTests.Schema
{
  public sealed class AuthSessionMigrationTests
  {
    private const string LegacyMigration = "20260723094106_addDemoUserCollumn";
    private const string SessionMigration = "20261218154819_AddAuthSessionHistory";

    [Fact]
    public async Task MigrateAsync_SeededLegacyCredentials_InvalidatesCredentialsAndPreservesData() {
      SqlServerDatabaseFixture fixture = new();
      try {
        await fixture.InitializeAsync(LegacyMigration);
        string userId = Guid.NewGuid().ToString();
        string email = $"migration-{userId}@example.test";
        DateTimeOffset createdAtUtc = DateTimeOffset.UtcNow;
        Guid tokenId = Guid.NewGuid();
        PayCycleSetting setting = new() {
          UserId = userId,
          AnchorStartDate = new DateOnly(2026, 11, 1),
          PayCycleType = PayCycleType.Fortnightly,
          CreatedAtUtc = createdAtUtc,
          UpdatedAtUtc = createdAtUtc
        };

        // Arrange: seed the old schema before upgrading it.
        await using (JenianAuthDbContext auth = fixture.CreateAuthDbContext()) {
          auth.Users.Add(new ApplicationUser { Id = userId, UserName = email, Email = email });
          auth.RefreshTokens.Add(new RefreshToken {
            Id = tokenId,
            UserId = userId,
            Token = Convert.ToBase64String(new byte[64]),
            DeviceId = Guid.NewGuid(),
            CreatedAt = createdAtUtc.UtcDateTime,
            ExpiredAt = createdAtUtc.AddDays(7).UtcDateTime
          });
          await auth.SaveChangesAsync();
          Assert.True(await auth.RefreshTokens.AnyAsync(token => token.Id == tokenId));
        }
        await using (JenianDbContext app = fixture.CreateAppDbContext()) {
          app.PayCycleSettings.Add(setting);
          await app.SaveChangesAsync();
        }

        // Act: apply the new migration to the seeded auth database.
        await using (JenianAuthDbContext auth = fixture.CreateAuthDbContext()) {
          await auth.GetService<IMigrator>().MigrateAsync(SessionMigration);
        }

        // Assert: neither the old credentials nor a replacement session survives the upgrade.
        await using (JenianAuthDbContext auth = fixture.CreateAuthDbContext()) {
          Assert.False(await auth.RefreshTokens.AnyAsync());
          Assert.False(await auth.Set<AuthSession>().AnyAsync());
          Assert.False(await auth.Set<RefreshTokenHistoryEntry>().AnyAsync());
          Assert.Equal(email, (await auth.Users.SingleAsync(user => user.Id == userId)).Email);
        }
        await using (JenianDbContext app = fixture.CreateAppDbContext()) {
          PayCycleSetting saved = await app.PayCycleSettings.SingleAsync(row => row.Id == setting.Id);
          Assert.Equal(userId, saved.UserId);
          Assert.Equal(setting.AnchorStartDate, saved.AnchorStartDate);
          Assert.Equal(setting.PayCycleType, saved.PayCycleType);
        }

        // Downgrading must not recreate the legacy credentials.
        await using (JenianAuthDbContext auth = fixture.CreateAuthDbContext()) {
          await auth.GetService<IMigrator>().MigrateAsync(LegacyMigration);
          Assert.False(await auth.RefreshTokens.AnyAsync());
          Assert.Equal(email, (await auth.Users.SingleAsync(user => user.Id == userId)).Email);
        }
      } finally {
        await fixture.DisposeAsync();
      }
    }
  }
}