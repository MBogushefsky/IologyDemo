using IologyDemo.Domain.Users;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IologyDemo.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Users");

        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id)
            .HasConversion(id => id.Value, value => new UserId(value))
            .ValueGeneratedNever();

        builder.Property(u => u.Email)
            .HasConversion(e => e.Value, v => Email.Create(v).Value)
            .HasMaxLength(Email.MaxLength)
            .IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();

        builder.OwnsOne(u => u.FullName, name =>
        {
            name.Property(n => n.FirstName).HasColumnName("FirstName")
                .HasMaxLength(FullName.MaxPartLength).IsRequired();
            name.Property(n => n.LastName).HasColumnName("LastName")
                .HasMaxLength(FullName.MaxPartLength).IsRequired();
        });

        builder.Property(u => u.PasswordHash)
            .HasConversion(p => p.Value, v => PasswordHash.FromHashed(v).Value)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(u => u.Role).HasConversion<int>();
        builder.Property(u => u.Status).HasConversion<int>();

        builder.Property(u => u.CreatedAtUtc).IsRequired();
        builder.Property(u => u.UpdatedAtUtc).IsRequired();
        builder.Property(u => u.FailedLoginAttempts).IsRequired().HasDefaultValue(0);
        builder.Property(u => u.LockoutEndUtc);

        builder.OwnsMany(u => u.RefreshTokens, tokens =>
        {
            tokens.ToTable("RefreshTokens");
            tokens.WithOwner().HasForeignKey("UserId");
            tokens.HasKey(t => t.Id);
            tokens.Property(t => t.Id).ValueGeneratedNever();
            tokens.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
            tokens.HasIndex(t => t.TokenHash).IsUnique();
            tokens.Property(t => t.ExpiresAtUtc).IsRequired();
            tokens.Property(t => t.CreatedAtUtc).IsRequired();
            tokens.Property(t => t.RevokedAtUtc);
            tokens.Property(t => t.ReplacedByTokenHash).HasMaxLength(128);
        });

        builder.Ignore(u => u.DomainEvents);
    }
}
