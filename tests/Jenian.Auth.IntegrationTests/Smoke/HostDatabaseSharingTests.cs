using Jenian.Auth.IntegrationTests.Fixtures;
using Jenian.Infrastructure.Identity;
using Jenian.Infrastructure.Persistence.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Jenian.Auth.IntegrationTests.Smoke
{
  public sealed class HostDatabaseSharingTests : IClassFixture<AuthApiFixture>
  {
    private readonly AuthApiFixture _api;

    public HostDatabaseSharingTests(AuthApiFixture api) {
      _api = api;
    }

    [Fact]
    public async Task SaveChangesAsync_UserSavedThroughHostA_IsReadableThroughHostB() {
      // Arrange
      string userId = Guid.NewGuid().ToString();
      string email = $"shared-host-{userId}@example.test";
      Assert.NotSame(_api.FactoryA.Services, _api.FactoryB.Services);
      Assert.NotSame(_api.ClientA, _api.ClientB);

      // Act
      await using (AsyncServiceScope writeScope = _api.FactoryA.Services.CreateAsyncScope()) {
        JenianAuthDbContext context = writeScope.ServiceProvider
          .GetRequiredService<JenianAuthDbContext>();
        Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", context.Database.ProviderName);

        context.Users.Add(new ApplicationUser {
          Id = userId,
          UserName = email,
          Email = email
        });

        await context.SaveChangesAsync(CancellationToken.None);
      }

      // Assert
      await using AsyncServiceScope readScope = _api.FactoryB.Services.CreateAsyncScope();
      JenianAuthDbContext readContext = readScope.ServiceProvider
        .GetRequiredService<JenianAuthDbContext>();
      Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", readContext.Database.ProviderName);

      ApplicationUser savedUser = await readContext.Users
        .AsNoTracking()
        .SingleAsync(user => user.Id == userId, CancellationToken.None);

      Assert.Equal(email, savedUser.UserName);
      Assert.Equal(email, savedUser.Email);
    }
  }
}