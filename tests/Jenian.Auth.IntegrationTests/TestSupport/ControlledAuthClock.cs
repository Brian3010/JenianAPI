using Jenian.Application.Abstractions.Auth;

namespace Jenian.Auth.IntegrationTests.TestSupport
{
  public sealed class ControlledAuthClock : TimeProvider, IAuthLifecycleClock
  {
    private DateTimeOffset _utcNow;
    private readonly Lock _lock = new();

    public ControlledAuthClock(DateTimeOffset initialTime) {
      _utcNow = initialTime.ToUniversalTime();
    }

    public override DateTimeOffset GetUtcNow() {
      lock (_lock) {
        return _utcNow;
      }
    }

    public Task<DateTimeOffset> GetUtcNowAsync(CancellationToken cancellationToken = default) {
      cancellationToken.ThrowIfCancellationRequested();

      return Task.FromResult(GetUtcNow());
    }

    public void Advance(TimeSpan amount) {

      if (amount < TimeSpan.Zero)
        throw new ArgumentOutOfRangeException(
          nameof(amount), "Time cannot advance by a negative duration.");
      lock (_lock) {
        _utcNow = _utcNow.Add(amount);
      }
    }


  }
}
