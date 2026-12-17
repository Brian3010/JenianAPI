using Jenian.Application.Abstractions.Auth;
using Jenian.Auth.IntegrationTests.Fixtures;
using Jenian.Auth.IntegrationTests.TestSupport;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Jenian.Auth.IntegrationTests.FixtureTests
{
  public sealed class AuthApiFactoryTests
  {
    [Fact]
    public async Task Services_SharedClock_BothHostsObserveTheSameTimeAdvance() {
      // Arrange: no database contexts are opened by this host configuration test.
      SqlServerDatabaseFixture database = new();
      DateTimeOffset initialTime = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
      DateTimeOffset expectedTime = new(2026, 11, 1, 0, 0, 20, TimeSpan.Zero);
      ControlledAuthClock clock = new(initialTime);
      await using AuthApiFactory factoryA = new(database, clock);
      await using AuthApiFactory factoryB = new(database, clock);

      TimeProvider applicationClockA = factoryA.Services.GetRequiredService<TimeProvider>();
      TimeProvider applicationClockB = factoryB.Services.GetRequiredService<TimeProvider>();
      IAuthLifecycleClock lifecycleClockA = factoryA.Services.GetRequiredService<IAuthLifecycleClock>();
      IAuthLifecycleClock lifecycleClockB = factoryB.Services.GetRequiredService<IAuthLifecycleClock>();

      Assert.NotSame(factoryA.Services, factoryB.Services);
      Assert.Same(clock, applicationClockA);
      Assert.Same(clock, applicationClockB);
      Assert.Same(clock, lifecycleClockA);
      Assert.Same(clock, lifecycleClockB);

      // Act
      clock.Advance(TimeSpan.FromSeconds(20));

      // Assert
      Assert.Equal(expectedTime, applicationClockA.GetUtcNow());
      Assert.Equal(expectedTime, applicationClockB.GetUtcNow());
      Assert.Equal(expectedTime, await lifecycleClockA.GetUtcNowAsync(CancellationToken.None));
      Assert.Equal(expectedTime, await lifecycleClockB.GetUtcNowAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Services_TestHostConfiguration_UsesTestingEnvironmentAndDisablesStartupMigrations() {
      // Arrange: host configuration can be checked without opening a database context.
      SqlServerDatabaseFixture database = new();
      ControlledAuthClock clock = new(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
      await using AuthApiFactory factory = new(database, clock);

      // Act: accessing Services starts the test host.
      IHostEnvironment environment = factory.Services.GetRequiredService<IHostEnvironment>();
      IConfiguration configuration = factory.Services.GetRequiredService<IConfiguration>();

      // Assert
      Assert.Equal("Testing", environment.EnvironmentName);
      Assert.Equal("false", configuration["RUN_MIGRATIONS"]);
    }

    [Fact]
    public void Constructor_NullDatabaseFixture_ThrowsArgumentNullException() {
      // Act / Assert
      Assert.Throws<ArgumentNullException>(() => {
        ControlledAuthClock clock = new(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
        using AuthApiFactory factory = new(null!, clock);
      });
    }
  }
}