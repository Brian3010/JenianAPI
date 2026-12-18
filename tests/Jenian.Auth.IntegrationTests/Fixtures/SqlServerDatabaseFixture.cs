using Jenian.Auth.IntegrationTests.TestSupport;
using Jenian.Infrastructure.Persistence.App;
using Jenian.Infrastructure.Persistence.Auth;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Jenian.Auth.IntegrationTests.Fixtures
{
  public sealed class SqlServerDatabaseFixture : IAsyncLifetime
  {
    private string? _authDatabaseName;
    private string? _authConnectionString;

    private string? _appDatabaseName;
    private string? _appConnectionString;
    public AuthSaveChangesInterceptor AuthSaveFailures { get; } = new();

    public Task InitializeAsync() => InitializeAsync(authTargetMigration: null);

    public async Task InitializeAsync(string? authTargetMigration) {
      var connectionString = Environment.GetEnvironmentVariable("JENIAN_TEST_SQL_CONNECTION");

      if (string.IsNullOrWhiteSpace(connectionString)) {
        throw new InvalidOperationException("JENIAN_TEST_SQL_CONNECTION must be configured");
      }

      var sqlStringBuilder = new SqlConnectionStringBuilder(connectionString);

      _authDatabaseName = $"JenianAuthTests_{Guid.NewGuid():N}";
      sqlStringBuilder.InitialCatalog = _authDatabaseName;
      _authConnectionString = sqlStringBuilder.ConnectionString;
      await using var dbAuthContext = CreateAuthDbContext();
      await dbAuthContext.GetService<IMigrator>().MigrateAsync(authTargetMigration);

      _appDatabaseName = $"JenianAppTests_{Guid.NewGuid():N}";
      sqlStringBuilder.InitialCatalog = _appDatabaseName;
      _appConnectionString = sqlStringBuilder.ConnectionString;
      await using var dbAppContext = CreateAppDbContext();
      await dbAppContext.Database.MigrateAsync();
    }

    public JenianAuthDbContext CreateAuthDbContext() {

      if (string.IsNullOrWhiteSpace(_authConnectionString)) {
        throw new InvalidOperationException("Initialization must run first");
      }

      return new JenianAuthDbContext(new DbContextOptionsBuilder<JenianAuthDbContext>()
        .UseSqlServer(_authConnectionString)
        .AddInterceptors(AuthSaveFailures)
        .Options);
    }


    public JenianDbContext CreateAppDbContext() {
      if (string.IsNullOrWhiteSpace(_appConnectionString)) {
        throw new InvalidOperationException("Initialization must run first");
      }

      return new JenianDbContext(new DbContextOptionsBuilder<JenianDbContext>()
        .UseSqlServer(_appConnectionString).Options
        );

    }

    private async Task DeleteAuthDatabaseAsync() {
      if (string.IsNullOrWhiteSpace(_authConnectionString) || string.IsNullOrWhiteSpace(_authDatabaseName)) return;

      // Get databaseName
      var initialCatalog = new SqlConnectionStringBuilder(_authConnectionString).InitialCatalog;
      if (!_authDatabaseName.StartsWith("JenianAuthTests_") || !string.Equals(initialCatalog, _authDatabaseName, StringComparison.Ordinal)) {
        throw new InvalidOperationException("Refusing to delete a database that does not match this fixture");
      }

      await using var dbContext = CreateAuthDbContext();

      await dbContext.Database.EnsureDeletedAsync();

      _authDatabaseName = null;
      _authConnectionString = null;
    }

    private async Task DeleteAppDatabaseAsync() {
      if (string.IsNullOrWhiteSpace(_appConnectionString) || string.IsNullOrWhiteSpace(_appDatabaseName)) return;

      var initialCataLog = new SqlConnectionStringBuilder(_appConnectionString).InitialCatalog;
      if (!_appDatabaseName.StartsWith("JenianAppTests_") || !string.Equals(initialCataLog, _appDatabaseName, StringComparison.Ordinal)) {
        throw new InvalidOperationException("Refusing to delete a database that does not match this fixture");
      }

      await using var dbContext = CreateAppDbContext();
      await dbContext.Database.EnsureDeletedAsync();

      _appConnectionString = null;
      _appDatabaseName = null;

    }

    public async Task DisposeAsync() {

      await Task.WhenAll(
        DeleteAuthDatabaseAsync(),
        DeleteAppDatabaseAsync()
        );

    }
  }
}