using Jenian.Auth.IntegrationTests.Fixtures;
using Jenian.Infrastructure.Identity;
using Jenian.Infrastructure.Persistence.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Jenian.Auth.IntegrationTests.Smoke
{
  public sealed class AuthPersistenceFaultTests : IClassFixture<AuthApiFixture>
  {
    private readonly AuthApiFixture _api;

    public AuthPersistenceFaultTests(AuthApiFixture api) {
      _api = api;
    }

    [Fact]
    public async Task SaveChangesAsync_InjectedFailure_FailsOnceAcrossHosts() {
      // Arrange
      string failedUserId = Guid.NewGuid().ToString();
      string savedUserId = Guid.NewGuid().ToString();
      string savedEmail = $"after-fault-{savedUserId}@example.test";
      InvalidOperationException expectedFailure = new("Injected auth save failure.");
      _api.AuthSaveFailures.FailNextSave(expectedFailure);

      // Act: the first host must encounter the scheduled failure before writing.
      await using (AsyncServiceScope failedScope = _api.FactoryA.Services.CreateAsyncScope()) {
        JenianAuthDbContext context = failedScope.ServiceProvider
          .GetRequiredService<JenianAuthDbContext>();
        string failedEmail = $"failed-save-{failedUserId}@example.test";
        context.Users.Add(new ApplicationUser {
          Id = failedUserId,
          UserName = failedEmail,
          Email = failedEmail
        });

        InvalidOperationException actualFailure = await Assert.ThrowsAsync<InvalidOperationException>(
          () => context.SaveChangesAsync(CancellationToken.None));
        Assert.Same(expectedFailure, actualFailure);
      }

      // Assert: a fresh scope on the other host sees no failed write and can save normally.
      await using (AsyncServiceScope successfulScope = _api.FactoryB.Services.CreateAsyncScope()) {
        JenianAuthDbContext context = successfulScope.ServiceProvider
          .GetRequiredService<JenianAuthDbContext>();
        Assert.False(await context.Users.AnyAsync(
          user => user.Id == failedUserId, CancellationToken.None));

        context.Users.Add(new ApplicationUser {
          Id = savedUserId,
          UserName = savedEmail,
          Email = savedEmail
        });
        await context.SaveChangesAsync(CancellationToken.None);
      }

      await using AsyncServiceScope readScope = _api.FactoryA.Services.CreateAsyncScope();
      JenianAuthDbContext readContext = readScope.ServiceProvider
        .GetRequiredService<JenianAuthDbContext>();
      ApplicationUser savedUser = await readContext.Users
        .AsNoTracking()
        .SingleAsync(user => user.Id == savedUserId, CancellationToken.None);
      Assert.Equal(savedEmail, savedUser.UserName);
      Assert.Equal(savedEmail, savedUser.Email);
    }
  }
}