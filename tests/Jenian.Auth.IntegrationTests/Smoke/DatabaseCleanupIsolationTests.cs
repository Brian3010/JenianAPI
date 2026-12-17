using Jenian.Auth.IntegrationTests.Fixtures;
using Jenian.Domain.Entities;
using Jenian.Infrastructure.Identity;
using Jenian.Infrastructure.Persistence.App;
using Jenian.Infrastructure.Persistence.Auth;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Jenian.Auth.IntegrationTests.Smoke
{
  public sealed class DatabaseCleanupIsolationTests
  {
    [Fact]
    public async Task DisposeAsync_TwoInitializedFixtures_DeletesOnlyOwnedDatabases() {
      // Arrange: each fixture owns a different auth/application database pair.
      SqlServerDatabaseFixture firstFixture = new();
      SqlServerDatabaseFixture secondFixture = new();
      using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(60));
      try {
        await firstFixture.InitializeAsync();
        await secondFixture.InitializeAsync();

        string firstAuthConnection;
        string firstAppConnection;
        await using (JenianAuthDbContext auth = firstFixture.CreateAuthDbContext()) {
          firstAuthConnection = auth.Database.GetDbConnection().ConnectionString;
        }
        await using (JenianDbContext app = firstFixture.CreateAppDbContext()) {
          firstAppConnection = app.Database.GetDbConnection().ConnectionString;
        }

        string secondAuthConnection;
        string secondAppConnection;
        string userId = Guid.NewGuid().ToString();
        string email = $"surviving-fixture-{userId}@example.test";
        DateOnly anchorStartDate = new(2026, 11, 1);
        DateTimeOffset timestamp = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
        await using (JenianAuthDbContext auth = secondFixture.CreateAuthDbContext()) {
          secondAuthConnection = auth.Database.GetDbConnection().ConnectionString;
          auth.Users.Add(new ApplicationUser {
            Id = userId,
            UserName = email,
            Email = email
          });
          await auth.SaveChangesAsync(timeout.Token);
        }
        await using (JenianDbContext app = secondFixture.CreateAppDbContext()) {
          secondAppConnection = app.Database.GetDbConnection().ConnectionString;
          app.PayCycleSettings.Add(new PayCycleSetting {
            UserId = userId,
            AnchorStartDate = anchorStartDate,
            PayCycleType = PayCycleType.Fortnightly,
            CreatedAtUtc = timestamp,
            UpdatedAtUtc = timestamp
          });
          await app.SaveChangesAsync(timeout.Token);
        }

        Assert.NotEqual(
          new SqlConnectionStringBuilder(firstAuthConnection).InitialCatalog,
          new SqlConnectionStringBuilder(secondAuthConnection).InitialCatalog);
        Assert.NotEqual(
          new SqlConnectionStringBuilder(firstAppConnection).InitialCatalog,
          new SqlConnectionStringBuilder(secondAppConnection).InitialCatalog);
        Assert.True(await DatabaseExistsAsync(firstAuthConnection, timeout.Token));
        Assert.True(await DatabaseExistsAsync(firstAppConnection, timeout.Token));

        // Act: dispose only the first fixture after all its contexts have been disposed.
        await firstFixture.DisposeAsync();

        // Assert: its databases are gone, while the other fixture's databases and data survive.
        Assert.False(await DatabaseExistsAsync(firstAuthConnection, timeout.Token));
        Assert.False(await DatabaseExistsAsync(firstAppConnection, timeout.Token));
        Assert.True(await DatabaseExistsAsync(secondAuthConnection, timeout.Token));
        Assert.True(await DatabaseExistsAsync(secondAppConnection, timeout.Token));

        await using (JenianAuthDbContext auth = secondFixture.CreateAuthDbContext()) {
          ApplicationUser user = await auth.Users.AsNoTracking()
            .SingleAsync(candidate => candidate.Id == userId, timeout.Token);
          Assert.Equal(email, user.UserName);
          Assert.Equal(email, user.Email);
        }
        await using (JenianDbContext app = secondFixture.CreateAppDbContext()) {
          PayCycleSetting setting = await app.PayCycleSettings.AsNoTracking()
            .SingleAsync(candidate => candidate.UserId == userId, timeout.Token);
          Assert.Equal(anchorStartDate, setting.AnchorStartDate);
          Assert.Equal(PayCycleType.Fortnightly, setting.PayCycleType);
        }
      } finally {
        // Also handles partial initialization or  an assertion failing before the explicit disposal.
        await Task.WhenAll(firstFixture.DisposeAsync(), secondFixture.DisposeAsync());
      }
    }

    private static async Task<bool> DatabaseExistsAsync(
      string connectionString,
      CancellationToken cancellationToken) {
      SqlConnectionStringBuilder builder = new(connectionString);
      string databaseName = builder.InitialCatalog;
      builder.InitialCatalog = "master";

      // Read server metadata only; all database deletion remains inside the owning fixture.
      await using SqlConnection connection = new(builder.ConnectionString);
      await connection.OpenAsync(cancellationToken);
      await using SqlCommand command = connection.CreateCommand();
      command.CommandText = "SELECT COUNT(*) FROM sys.databases WHERE name = @databaseName";
      command.Parameters.Add("@databaseName", SqlDbType.NVarChar, 128).Value = databaseName;
      int count = (int)(await command.ExecuteScalarAsync(cancellationToken))!;
      return count > 0;
    }
  }
}