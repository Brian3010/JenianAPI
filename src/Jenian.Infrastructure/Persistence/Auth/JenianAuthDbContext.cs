using Jenian.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Jenian.Infrastructure.Persistence.Auth
{
  /* Add DbContext so Entity Framework Core (EF Core) can:
   *  know what tables to create in the database, in this case this class inherits from
   *    identityDbContext<IdentityUser>.
   *
   *  Track and save custom data if has one (e.g., Shifts, Expenses)
   *  Work with ASP.NET Identity tables
   *
   */
  public class JenianAuthDbContext : IdentityDbContext<ApplicationUser>

  {

    public JenianAuthDbContext(DbContextOptions<JenianAuthDbContext> options) : base(options) {

    }


    // Create tables
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<ApplicationUser> ApplicationUser { get; set; }
    public DbSet<AuthSession> AuthSession { get; set; }


    protected override void OnModelCreating(ModelBuilder builder) {
      base.OnModelCreating(builder);

      builder.Entity<RefreshToken>()
            .HasOne(rt => rt.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(rt => rt.UserId)
            .OnDelete(DeleteBehavior.Cascade);


      // using index to help clean up expired demo users efficiently
      builder.Entity<ApplicationUser>()
            .HasIndex(user => new {
              user.IsDemoUser,
              user.DemoExpiresAtUtc
            });

      builder.Entity<AuthSession>()
        .HasOne(s => s.User)
        .WithMany()
        .HasForeignKey(s => s.UserId)
        .IsRequired()
        .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<AuthSession>()
        .HasIndex(session => session.RevokedAtUtc);

      builder.Entity<AuthSession>()
        .HasIndex(session => session.SessionDeadlineUtc);

      builder.Entity<RefreshTokenHistoryEntry>()
        .HasOne(token => token.Session)
        .WithMany()
        .HasForeignKey(token => token.SessionId)
        .IsRequired()
        .OnDelete(DeleteBehavior.Cascade);

      builder.Entity<RefreshTokenHistoryEntry>()
        .HasIndex(token => token.SessionId)
        .IsUnique()
        .HasFilter("[ConsumedAtUtc] IS NULL");

      builder.Entity<RefreshTokenHistoryEntry>()
        .Property(token => token.Token)
        .HasMaxLength(88)
        .IsUnicode(false)
        .UseCollation("Latin1_General_100_BIN2");

      builder.Entity<RefreshTokenHistoryEntry>()
        .Property(token => token.ReplacementRefreshToken)
        .HasMaxLength(88)
        .IsUnicode(false)
        .UseCollation("Latin1_General_100_BIN2");

      builder.Entity<RefreshTokenHistoryEntry>()
        .HasIndex(token => token.Token)
        .IsUnique();

    }


  }
}
