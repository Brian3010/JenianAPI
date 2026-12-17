using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Jenian.Auth.IntegrationTests.TestSupport
{
  public sealed class AuthSaveChangesInterceptor : SaveChangesInterceptor
  {

    private Exception? _failure;
    private readonly Lock _lock = new();
    private AsyncTestBarrier? _nextSavebarrier;


    public void FailNextSave(Exception failure) {
      ArgumentNullException.ThrowIfNull(failure);
      lock (_lock) {
        _failure = failure;
      }
    }

    public AsyncTestBarrier PauseNextSave() {
      lock (_lock) {
        if (_nextSavebarrier is not null) {
          throw new InvalidOperationException("A save pause is already armed");
        }

        _nextSavebarrier = new AsyncTestBarrier();
        return _nextSavebarrier;
      }
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default) {

      cancellationToken.ThrowIfCancellationRequested();

      Exception? failure;
      AsyncTestBarrier? barrier;
      lock (_lock) {
        failure = _failure;
        _failure = null;

        barrier = _nextSavebarrier;
        _nextSavebarrier = null;
      }

      if (barrier is not null) {
        await barrier.ArriveAndWaitAsync(cancellationToken);
      }

      if (failure is not null) {
        throw failure;
      }

      return result;
    }

  }
}