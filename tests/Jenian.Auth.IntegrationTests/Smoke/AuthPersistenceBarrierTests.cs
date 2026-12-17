using Jenian.Auth.IntegrationTests.Fixtures;
using Jenian.Auth.IntegrationTests.TestSupport;
using Jenian.Infrastructure.Identity;
using Jenian.Infrastructure.Persistence.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Jenian.Auth.IntegrationTests.Smoke
{
  public sealed class AuthPersistenceBarrierTests : IClassFixture<AuthApiFixture>
  {
    private readonly AuthApiFixture _api;

    public AuthPersistenceBarrierTests(AuthApiFixture api) {
      _api = api;
    }

    [Fact]
    public async Task SaveChangesAsync_PausedOnHostA_HostBCanSaveBeforeHostAIsReleased() {
      // Arrange
      string pausedUserId = Guid.NewGuid().ToString();
      string concurrentUserId = Guid.NewGuid().ToString();
      string pausedEmail = $"paused-save-{pausedUserId}@example.test";
      string concurrentEmail = $"concurrent-save-{concurrentUserId}@example.test";
      using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(30));
      await using AsyncServiceScope pausedScope = _api.FactoryA.Services.CreateAsyncScope();
      JenianAuthDbContext pausedContext = pausedScope.ServiceProvider
        .GetRequiredService<JenianAuthDbContext>();
      pausedContext.Users.Add(new ApplicationUser {
        Id = pausedUserId,
        UserName = pausedEmail,
        Email = pausedEmail
      });
      AsyncTestBarrier barrier = _api.AuthSaveFailures.PauseNextSave();

      // Act
      Task<int> pausedSave = pausedContext.SaveChangesAsync(timeout.Token);
      try {
        await barrier.Reached.WaitAsync(timeout.Token);
        Assert.False(pausedSave.IsCompleted);

        await using AsyncServiceScope concurrentScope = _api.FactoryB.Services.CreateAsyncScope();
        JenianAuthDbContext concurrentContext = concurrentScope.ServiceProvider
          .GetRequiredService<JenianAuthDbContext>();
        Assert.False(await concurrentContext.Users.AnyAsync(
          user => user.Id == pausedUserId, timeout.Token));

        concurrentContext.Users.Add(new ApplicationUser {
          Id = concurrentUserId,
          UserName = concurrentEmail,
          Email = concurrentEmail
        });
        await concurrentContext.SaveChangesAsync(timeout.Token);
        Assert.False(pausedSave.IsCompleted);
      } finally {
        // Drain the paused save before disposing its context, even if an assertion fails.
        barrier.Release();
        await pausedSave.WaitAsync(timeout.Token);
      }

      // Assert: a fresh scope sees both completed writes after release.
      await using AsyncServiceScope readScope = _api.FactoryB.Services.CreateAsyncScope();
      JenianAuthDbContext readContext = readScope.ServiceProvider
        .GetRequiredService<JenianAuthDbContext>();
      List<string> savedUserIds = await readContext.Users
        .AsNoTracking()
        .Where(user => user.Id == pausedUserId || user.Id == concurrentUserId)
        .Select(user => user.Id)
        .ToListAsync(timeout.Token);
      Assert.Contains(pausedUserId, savedUserIds);
      Assert.Contains(concurrentUserId, savedUserIds);
    }
  }
}