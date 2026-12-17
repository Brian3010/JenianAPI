using Jenian.Application.Abstractions.Auth;
using Jenian.Auth.IntegrationTests.TestSupport;

namespace Jenian.Auth.IntegrationTests.FixtureTests
{
  public sealed class ControlledAuthClockTests
  {
    public static TheoryData<TimeSpan, DateTimeOffset> AdvanceCases => new() {
      { TimeSpan.FromSeconds(20), new DateTimeOffset(2026, 11, 1, 0, 0, 20, TimeSpan.Zero) },
      { TimeSpan.FromSeconds(90), new DateTimeOffset(2026, 11, 1, 0, 1, 30, TimeSpan.Zero) },
      { TimeSpan.FromMilliseconds(500), new DateTimeOffset(2026, 11, 1, 0, 0, 0, 500, TimeSpan.Zero) }
    };

    [Theory]
    [MemberData(nameof(AdvanceCases))]
    public async Task Advance_PositiveDuration_BothClockInterfacesReturnTheUpdatedInstant(
      TimeSpan amount,
      DateTimeOffset expectedTime) {
      // Arrange
      DateTimeOffset initialTime = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
      ControlledAuthClock clock = new(initialTime);
      TimeProvider applicationClock = clock;
      IAuthLifecycleClock lifecycleClock = clock;

      Assert.Equal(initialTime, applicationClock.GetUtcNow());
      Assert.Equal(initialTime, await lifecycleClock.GetUtcNowAsync(CancellationToken.None));

      // Act
      clock.Advance(amount);

      // Assert
      Assert.Equal(expectedTime, applicationClock.GetUtcNow());
      Assert.Equal(expectedTime, await lifecycleClock.GetUtcNowAsync(CancellationToken.None));
    }
  }
}