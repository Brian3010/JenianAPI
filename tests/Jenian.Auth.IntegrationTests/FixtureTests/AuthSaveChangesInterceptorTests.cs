using Jenian.Auth.IntegrationTests.TestSupport;
using Jenian.Infrastructure.Persistence.Auth;
using Microsoft.EntityFrameworkCore;

namespace Jenian.Auth.IntegrationTests.FixtureTests
{
  public sealed class AuthSaveChangesInterceptorTests
  {
    [Fact]
    public async Task SaveChangesAsync_ArmedBarrier_PausesOnlyTheNextSave() {
      // Arrange: these contexts contain no writes and need no database connection.
      AuthSaveChangesInterceptor interceptor = new();
      await using JenianAuthDbContext firstContext = CreateEmptyContext(interceptor);
      await using JenianAuthDbContext secondContext = CreateEmptyContext(interceptor);
      using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
      AsyncTestBarrier barrier = interceptor.PauseNextSave();

      // Act
      Task<int> pausedSave = firstContext.SaveChangesAsync(timeout.Token);
      try {
        await barrier.Reached.WaitAsync(timeout.Token);
        Assert.False(pausedSave.IsCompleted);

        // Assert: another context can save while the first remains paused.
        int savedRows = await secondContext.SaveChangesAsync(timeout.Token);
        Assert.Equal(0, savedRows);
        Assert.False(pausedSave.IsCompleted);
      } finally {
        barrier.Release();
        await pausedSave.WaitAsync(timeout.Token);
      }
    }

    [Fact]
    public async Task SaveChangesAsync_ArmedFailure_ThrowsOnceAcrossContexts() {
      // Arrange: empty contexts have no writes and need no database connection.
      AuthSaveChangesInterceptor interceptor = new();
      await using JenianAuthDbContext firstContext = CreateEmptyContext(interceptor);
      await using JenianAuthDbContext secondContext = CreateEmptyContext(interceptor);
      InvalidOperationException expectedFailure = new("Injected auth save failure.");
      interceptor.FailNextSave(expectedFailure);

      // Act / Assert
      InvalidOperationException actualFailure = await Assert.ThrowsAsync<InvalidOperationException>(
        () => firstContext.SaveChangesAsync(CancellationToken.None));
      Assert.Same(expectedFailure, actualFailure);

      int savedRows = await secondContext.SaveChangesAsync(CancellationToken.None);
      Assert.Equal(0, savedRows);
    }

    private static JenianAuthDbContext CreateEmptyContext(AuthSaveChangesInterceptor interceptor) {
      DbContextOptions<JenianAuthDbContext> options = new DbContextOptionsBuilder<JenianAuthDbContext>()
        .UseSqlServer("Server=localhost;Database=UnusedFaultInjectionTest;Integrated Security=True;TrustServerCertificate=True;")
        .AddInterceptors(interceptor)
        .Options;

      return new JenianAuthDbContext(options);
    }
  }
}