namespace Jenian.Infrastructure.Identity
{
  public class RefreshTokenHistoryEntry
  {
    public required Guid Id { get; init; }
    public required string Token { get; init; }
    public required DateTimeOffset IssuedAtUtc { get; init; }
    public DateTimeOffset? ConsumedAtUtc { get; set; }
    public string? ReplacementRefreshToken { get; set; }
    public string? OriginalAccessToken { get; set; }
    public DateTimeOffset? OriginalAccessTokenExpiresAtUtc { get; set; }
    public DateTimeOffset? OriginalSessionDeadlineUtc { get; set; }
    public required Guid SessionId { get; init; }

    public AuthSession Session { get; set; } = null!;
  }
}