
using Jenian.Auth.IntegrationTests.TestSupport;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Jenian.Auth.IntegrationTests.Fixtures
{
  public sealed class AuthApiFixture : IAsyncLifetime
  {
    private readonly SqlServerDatabaseFixture _databaseFixture = new();

    private AuthApiFactory? _factoryA;
    private AuthApiFactory? _factoryB;
    private HttpClient? _clientA;
    private HttpClient? _clientB;

    public AuthSaveChangesInterceptor AuthSaveFailures =>
      _databaseFixture.AuthSaveFailures;

    public ControlledAuthClock Clock { get; } =
      new ControlledAuthClock(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));

    public AuthApiFactory FactoryA =>
      _factoryA ?? throw new InvalidOperationException("Initialize the fixture first.");

    public AuthApiFactory FactoryB =>
      _factoryB ?? throw new InvalidOperationException("Initialize the fixture first.");

    public HttpClient ClientA =>
      _clientA ?? throw new InvalidOperationException("Initialize the fixture first.");

    public HttpClient ClientB =>
      _clientB ?? throw new InvalidOperationException("Initialize the fixture first.");

    public async Task InitializeAsync() {
      // Prepare both disposable databases before starting either host.
      await _databaseFixture.InitializeAsync();

      // Separate factories create separate hosts and DI containers.
      // Both receive the same database fixture.
      _factoryA = new AuthApiFactory(_databaseFixture, Clock);
      _factoryB = new AuthApiFactory(_databaseFixture, Clock);

      WebApplicationFactoryClientOptions options = new() {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true
      };

      // Creating each client starts its corresponding test host.
      _clientA = _factoryA.CreateClient(options);
      _clientB = _factoryB.CreateClient(options);
    }

    public async Task DisposeAsync() {
      try {
        _clientA?.Dispose();
        _clientB?.Dispose();
      } finally {
        try {
          await Task.WhenAll(
            _factoryA?.DisposeAsync().AsTask() ?? Task.CompletedTask,
            _factoryB?.DisposeAsync().AsTask() ?? Task.CompletedTask);
        } finally {
          await _databaseFixture.DisposeAsync();
        }
      }
    }

  }
}
