using Jenian.Auth.IntegrationTests.Fixtures;
using Jenian.Infrastructure.Persistence.Auth;

namespace Jenian.Auth.IntegrationTests.FixtureTests
{
  public sealed class SqlServerDatabaseFixtureTests
  {
    [Fact]
    public async Task DisposeAsync_BeforeInitialization_CompletesSuccessfully() {
      // Arrange
      SqlServerDatabaseFixture fixture = new();

      // Act / Assert: cleanup must be safe when no database was configured.
      await fixture.DisposeAsync();
    }

    [Fact]
    public void CreateAuthDbContext_BeforeInitialization_ThrowsInvalidOperationException() {
      // Arrange
      SqlServerDatabaseFixture fixture = new();

      // Act / Assert
      Assert.Throws<InvalidOperationException>(() => {
        using JenianAuthDbContext context = fixture.CreateAuthDbContext();
      });
    }
  }
}