using Microsoft.EntityFrameworkCore;

namespace OrderFlow.Api.Auth;

public sealed class AuthDbContext(DbContextOptions<AuthDbContext> options) : DbContext(options)
{
    public const string Schema = "identity";

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<User>(user =>
        {
            user.HasIndex(u => u.Email).IsUnique();
            user.Property(u => u.Email).HasMaxLength(256);
            user.Property(u => u.Role).HasMaxLength(32);
        });

        modelBuilder.Entity<RefreshToken>(token =>
        {
            token.HasIndex(t => t.TokenHash).IsUnique();
            token.HasIndex(t => t.FamilyId);
            token.Property(t => t.TokenHash).HasMaxLength(64);
            // Si llegan dos refresh simultáneos con el mismo token, el segundo falla con un conflicto.
            token.Property<uint>("Version").IsRowVersion().HasColumnName("xmin").HasColumnType("xid");
        });
    }
}