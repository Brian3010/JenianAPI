using Jenian.Auth.IntegrationTests.Fixtures;
using Jenian.Domain.Entities;
using Jenian.Infrastructure.Identity;
using Jenian.Infrastructure.Persistence.App;
using Jenian.Infrastructure.Persistence.Auth;
using Microsoft.EntityFrameworkCore;

namespace Jenian.Auth.IntegrationTests.Smoke
{
  public sealed class DatabasePersistenceTests : IClassFixture<SqlServerDatabaseFixture>
  {
    private readonly SqlServerDatabaseFixture _databaseFixture;

    public DatabasePersistenceTests(SqlServerDatabaseFixture database) {
      _databaseFixture = database;
    }

    [Fact]
    public async Task SaveChangesAsync_PayCycleSettingSavedInOneContext_IsReadableFromAnotherContext() {
      // Arrange
      string userId = Guid.NewGuid().ToString();
      DateOnly anchorStartDate = new(2026, 11, 1);
      DateTimeOffset timestamp = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
      PayCycleSetting setting = new() {
        UserId = userId,
        AnchorStartDate = anchorStartDate,
        PayCycleType = PayCycleType.Fortnightly,
        CreatedAtUtc = timestamp,
        UpdatedAtUtc = timestamp
      };

      // Act
      await using (JenianDbContext writeContext = _databaseFixture.CreateAppDbContext()) {
        Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", writeContext.Database.ProviderName);

        writeContext.PayCycleSettings.Add(setting);
        await writeContext.SaveChangesAsync(CancellationToken.None);
      }

      // Assert
      await using JenianDbContext readContext = _databaseFixture.CreateAppDbContext();
      Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", readContext.Database.ProviderName);

      PayCycleSetting savedSetting = await readContext.PayCycleSettings
        .AsNoTracking()
        .SingleAsync(candidate => candidate.Id == setting.Id, CancellationToken.None);

      Assert.Equal(userId, savedSetting.UserId);
      Assert.Equal(anchorStartDate, savedSetting.AnchorStartDate);
      Assert.Equal(PayCycleType.Fortnightly, savedSetting.PayCycleType);
    }

    [Fact]
    public async Task SaveChangesAsync_UserSavedInOneContext_IsReadableFromAnotherContext() {
      // Arrange
      string userId = Guid.NewGuid().ToString();
      string email = $"fixture-{userId}@example.test";

      // Act
      await using (JenianAuthDbContext writeContext = _databaseFixture.CreateAuthDbContext()) {
        Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", writeContext.Database.ProviderName);

        writeContext.Users.Add(new ApplicationUser {
          Id = userId,
          UserName = email,
          Email = email
        });

        await writeContext.SaveChangesAsync(CancellationToken.None);
      }

      // Assert
      await using JenianAuthDbContext readContext = _databaseFixture.CreateAuthDbContext();
      Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", readContext.Database.ProviderName);

      ApplicationUser savedUser = await readContext.Users
        .AsNoTracking()
        .SingleAsync(user => user.Id == userId, CancellationToken.None);

      Assert.Equal(email, savedUser.UserName);
      Assert.Equal(email, savedUser.Email);
    }
  }
}