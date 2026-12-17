namespace Jenian.Auth.IntegrationTests.TestSupport
{
  public sealed class AsyncTestBarrier
  {
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);


    public Task Reached => _reached.Task;

    public async Task ArriveAndWaitAsync(CancellationToken cancellationToken = default) {
      cancellationToken.ThrowIfCancellationRequested();

      _reached.TrySetResult();

      await _released.Task.WaitAsync(cancellationToken);

    }

    public void Release() => _released.TrySetResult();


  }
}
