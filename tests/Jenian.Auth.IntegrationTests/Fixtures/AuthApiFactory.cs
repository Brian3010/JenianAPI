using Jenian.Application.Abstractions.AI;
using Jenian.Application.Abstractions.Auth;
using Jenian.Application.Abstractions.Messaging;
using Jenian.Application.Abstractions.Storage;
using Jenian.Auth.IntegrationTests.TestSupport;
using Jenian.Infrastructure.BackgroundJobs;
using Jenian.Infrastructure.Persistence.App;
using Jenian.Infrastructure.Persistence.Auth;
using Jenian.Infrastructure.storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Moq;

namespace Jenian.Auth.IntegrationTests.Fixtures
{
  public sealed class AuthApiFactory : WebApplicationFactory<Jenian.API.Program>
  {
    private readonly SqlServerDatabaseFixture _databaseFixture;

    private readonly ControlledAuthClock _clock;

    public AuthApiFactory(SqlServerDatabaseFixture database, ControlledAuthClock clock) {
      ArgumentNullException.ThrowIfNull(database);
      ArgumentNullException.ThrowIfNull(clock);

      _databaseFixture = database;
      _clock = clock;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) {

      builder.UseEnvironment("Testing");

      string contentRoot = Path.Combine(
        AppContext.BaseDirectory, "AuthTestHostContent");


      Directory.CreateDirectory(contentRoot);
      builder.UseContentRoot(contentRoot);

      Dictionary<string, string?> testSettings = new() {
        ["RUN_MIGRATIONS"] = "false",
        ["JenianAPI:BaseUrl"] = "https://jenian-tests.invalid",

        ["jwt:Issuer"] = "jenian-integration-tests",
        ["jwt:Audience"] = "jenian-integration-tests",
        ["jwt:Key"] = "jenian-tests-only-signing-key-0123456789-0123456789",

        ["AzureBlobStorage:AccountUrl"] = "https://storage.invalid",
        ["AzureBlobStorage:ContainerName"] = "integration-tests",

        ["AuthCookies:AccessTokenMinutes"] = "30",
        ["AuthCookies:RefreshTokenDays"] = "7",
        ["AuthCookies:DeviceIdDays"] = "7"
      };

      /**
       * UseSetting supplies settings for early host and application initialisation.
       * ConfigureAppConfiguration makes the final application configuration use our explicit test settings.
       */
      foreach (KeyValuePair<string, string?> setting in testSettings) {
        builder.UseSetting(setting.Key, setting.Value);
      }

      builder.ConfigureAppConfiguration((context, configBuilder) => {
        configBuilder.Sources.Clear();
        configBuilder.AddInMemoryCollection(testSettings);
      });



      builder.ConfigureTestServices(services => {
        services.RemoveAll<JenianAuthDbContext>();
        services.RemoveAll<DbContextOptions<JenianAuthDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<JenianAuthDbContext>>();

        services.AddScoped<JenianAuthDbContext>(_ => _databaseFixture.CreateAuthDbContext());

        services.RemoveAll<JenianDbContext>();
        services.RemoveAll<DbContextOptions<JenianDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<JenianDbContext>>();

        services.AddScoped<JenianDbContext>(_ => _databaseFixture.CreateAppDbContext());

        services.RemoveAll<TimeProvider>();
        services.RemoveAll<IAuthLifecycleClock>();

        services.AddSingleton<TimeProvider>(_clock);
        services.AddSingleton<IAuthLifecycleClock>(_clock);



        ServiceDescriptor[] workersRegistrations = services
        .Where(descriptor =>
          descriptor.ServiceType == typeof(IHostedService)
          && (
           descriptor.ImplementationType == typeof(ShiftExtractionWorker)
          || descriptor.ImplementationType == typeof(DeliveryExtractionWorker)
          || descriptor.ImplementationType == typeof(BlobContainerInitialiser))
        ).ToArray();

        foreach (ServiceDescriptor registration in workersRegistrations) {
          services.Remove(registration);
        }

        services.RemoveAll<ITelegramMessenger>();
        services.AddScoped<ITelegramMessenger>(
          _ => new Mock<ITelegramMessenger>(MockBehavior.Strict).Object);

        services.RemoveAll<ITelegramService>();
        services.AddScoped<ITelegramService>(
          _ => new Mock<ITelegramService>(MockBehavior.Strict).Object);

        services.RemoveAll<IRosterExtractor>();
        services.AddScoped<IRosterExtractor>(
          _ => new Mock<IRosterExtractor>(MockBehavior.Strict).Object);

        services.RemoveAll<IParserService>();
        services.AddScoped<IParserService>(
          _ => new Mock<IParserService>(MockBehavior.Strict).Object);

        services.RemoveAll<IOpenAiService>();
        services.AddScoped<IOpenAiService>(
          _ => new Mock<IOpenAiService>(MockBehavior.Strict).Object);

        services.RemoveAll<IBlobStorageService>();
        services.AddSingleton<IBlobStorageService>(
          _ => new Mock<IBlobStorageService>(MockBehavior.Strict).Object);




      });


    }
  }
}
