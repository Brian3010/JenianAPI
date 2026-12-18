namespace Jenian.Infrastructure.Identity
{
  public class AuthSession
  {
    public required Guid Id { get; init; }
    public required string UserId { get; init; }
    public required Guid DeviceId { get; init; }
    public required DateTimeOffset CreatedAtUtc { get; init; }
    public required DateTimeOffset SessionDeadlineUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
    public string? RevocationReason { get; set; }

    // Navitation property
    public ApplicationUser User { get; set; } = null!;
  }
}
