using Jenian.Infrastructure.Identity;
using Jenian.Infrastructure.Persistence.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Jenian.Auth.IntegrationTests.Schema
{
  public sealed class AuthSessionModelTests
  {
    [Fact]
    public void Model_AuthSession_MapsSessionStateAndCascadingUserOwnership() {
      // Arrange
      using JenianAuthDbContext context = CreateContext();

      // Act
      IEntityType? session = context.Model.FindEntityType(typeof(AuthSession));

      // Assert
      Assert.NotNull(session);
      Assert.False(string.IsNullOrWhiteSpace(session.GetTableName()));
      Assert.Equal("Id", Assert.Single(session.FindPrimaryKey()!.Properties).Name);
      AssertProperty(session, "Id", typeof(Guid), false);
      AssertProperty(session, "UserId", typeof(string), false);
      AssertProperty(session, "DeviceId", typeof(Guid), false);
      AssertTimestamp(session, "CreatedAtUtc", false);
      AssertTimestamp(session, "SessionDeadlineUtc", false);
      AssertTimestamp(session, "RevokedAtUtc", true);
      AssertProperty(session, "RevocationReason", typeof(string), true);

      IForeignKey userOwnership = Assert.Single(session.GetForeignKeys(),
        foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(ApplicationUser));
      Assert.Equal("UserId", Assert.Single(userOwnership.Properties).Name);
      Assert.True(userOwnership.IsRequired);
      Assert.Equal(DeleteBehavior.Cascade, userOwnership.DeleteBehavior);
    }

    [Fact]
    public void Model_SessionTokenHistory_HasUniqueIndexForUnconsumedTokens() {
      // Arrange: index filters are available from the design-time model.
      using JenianAuthDbContext context = CreateContext();
      IEntityType? session = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(AuthSession));
      Assert.NotNull(session);

      // Act
      IForeignKey sessionOwnership = Assert.Single(session.GetReferencingForeignKeys(),
        foreignKey => foreignKey.DeclaringEntityType.FindProperty("ConsumedAtUtc") is not null);
      IProperty sessionKey = Assert.Single(sessionOwnership.Properties);
      IEntityType token = sessionOwnership.DeclaringEntityType;

      // Assert: an unfiltered unique index would also disallow multiple history rows.
      IIndex currentTokenIndex = Assert.Single(token.GetIndexes(),
        index => index.IsUnique && index.Properties.SequenceEqual([sessionKey]));
      string? filter = currentTokenIndex.GetFilter();
      Assert.NotNull(filter);
      Assert.Matches(@"(?i)^\s*\(*\s*(?:\[ConsumedAtUtc\]|ConsumedAtUtc)\s+IS\s+NULL\s*\)*\s*$", filter);
    }

    [Fact]
    public void Model_RefreshTokenValue_UsesBoundedBinaryStorageAndGlobalUniqueness() {
      // Arrange
      using JenianAuthDbContext context = CreateContext();
      IEntityType? history = context.GetService<IDesignTimeModel>().Model
        .FindEntityType(typeof(RefreshTokenHistoryEntry));
      Assert.NotNull(history);

      // Act
      IProperty tokenValue = AssertProperty(history, nameof(RefreshTokenHistoryEntry.Token), typeof(string), false);

      // Assert
      Assert.Matches(@"(?i)^(?:var)?char\(88\)$", tokenValue.GetColumnType());
      string? collation = tokenValue.GetCollation();
      Assert.NotNull(collation);
      Assert.Matches(@"(?i)(?:^|_)BIN2?(?:_|$)", collation);
      Assert.Contains(history.GetIndexes(), index =>
        index.IsUnique && index.Properties.SequenceEqual([tokenValue]) && index.GetFilter() is null);
    }

    [Fact]
    public void Model_RefreshTokenHistory_MapsOptionalOriginalRotationResult() {
      // Arrange
      using JenianAuthDbContext context = CreateContext();

      // Act
      IEntityType? history = context.Model.FindEntityType(typeof(RefreshTokenHistoryEntry));

      // Assert: an unconsumed token has no original rotation result yet.
      Assert.NotNull(history);
      IProperty replacementToken = AssertProperty(history, "ReplacementRefreshToken", typeof(string), true);
      Assert.Matches(@"(?i)^(?:var)?char\(88\)$", replacementToken.GetColumnType());
      AssertProperty(history, "OriginalAccessToken", typeof(string), true);
      AssertTimestamp(history, "OriginalAccessTokenExpiresAtUtc", true);
      AssertTimestamp(history, "OriginalSessionDeadlineUtc", true);
    }

    [Theory]
    [InlineData(nameof(AuthSession.UserId))]
    [InlineData(nameof(AuthSession.SessionDeadlineUtc))]
    [InlineData(nameof(AuthSession.RevokedAtUtc))]
    public void Model_AuthSessionLookupProperty_HasLeadingIndexColumn(string propertyName) {
      // Arrange
      using JenianAuthDbContext context = CreateContext();
      IEntityType? session = context.Model.FindEntityType(typeof(AuthSession));
      Assert.NotNull(session);

      // Act / Assert: a lookup can use an index beginning with the searched column.
      Assert.Contains(session.GetIndexes(), index => index.Properties[0].Name == propertyName);
    }

    [Fact]
    public void MigrationSnapshot_AuthModel_HasNoPendingChanges() {
      using JenianAuthDbContext context = CreateContext();

      Assert.False(context.Database.HasPendingModelChanges(),
        "The auth-context migration snapshot must match the current model.");
    }

    private static JenianAuthDbContext CreateContext() {
      // Inspecting SQL Server model metadata does not open a database connection.
      DbContextOptions<JenianAuthDbContext> options = new DbContextOptionsBuilder<JenianAuthDbContext>()
        .UseSqlServer("Server=unused;Database=JenianAuthModelTests;Integrated Security=True;TrustServerCertificate=True")
        .Options;
      return new JenianAuthDbContext(options);
    }

    private static IProperty AssertProperty(IEntityType entity, string name, Type clrType, bool nullable) {
      IProperty? property = entity.FindProperty(name);
      Assert.NotNull(property);
      Assert.Equal(clrType, property.ClrType);
      Assert.Equal(nullable, property.IsNullable);
      return property;
    }

    private static void AssertTimestamp(IEntityType entity, string name, bool nullable) {
      IProperty property = AssertProperty(entity, name,
        nullable ? typeof(DateTimeOffset?) : typeof(DateTimeOffset), nullable);
      Assert.Equal("datetimeoffset", property.GetColumnType());
    }
  }
}