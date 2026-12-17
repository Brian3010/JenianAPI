using Jenian.Auth.IntegrationTests.TestSupport;

namespace Jenian.Auth.IntegrationTests.FixtureTests
{
  public sealed class AsyncTestBarrierTests
  {
    [Fact]
    public async Task ArriveAndWaitAsync_BeforeRelease_RemainsPendingUntilReleased() {
      // Arrange
      AsyncTestBarrier barrier = new();
      using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));

      // Act
      Task pausedOperation = barrier.ArriveAndWaitAsync(timeout.Token);
      try {
        await barrier.Reached.WaitAsync(timeout.Token);

        // Assert: arriving must signal the test without letting the operation continue.
        Assert.False(pausedOperation.IsCompleted);
      } finally {
        // Always release the operation, including when an assertion fails.
        barrier.Release();
      }

      await pausedOperation.WaitAsync(timeout.Token);
    }
  }
}