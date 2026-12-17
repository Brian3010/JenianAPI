using Jenian.Auth.IntegrationTests.Fixtures;
using System.Net;

namespace Jenian.Auth.IntegrationTests.Smoke
{
  public sealed class HttpPostSmokeTests : IClassFixture<AuthApiFixture>
  {
    private readonly AuthApiFixture _api;

    public HttpPostSmokeTests(AuthApiFixture api) {
      _api = api;
    }

    [Fact]
    public async Task GetMe_WithoutCredentials_ReturnsUnauthorizedOnBothHosts() {
      //arrange
      using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(30));

      //Act
      using HttpResponseMessage responseA = await _api.ClientA
        .GetAsync("/api/Auth/get-me", timeout.Token);

      using HttpResponseMessage responseB = await _api.ClientB
        .GetAsync("/api/Auth/get-me", timeout.Token);

      //Assert
      Assert.Equal(HttpStatusCode.Unauthorized, responseA.StatusCode);
      Assert.Equal(HttpStatusCode.Unauthorized, responseB.StatusCode);

    }
  }
}
