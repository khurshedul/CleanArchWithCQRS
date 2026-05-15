using CleanArchWithCQRS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchWithCQRS.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(u => u.LastName).IsRequired().HasMaxLength(100);

        // Owned value object — Email
        builder.OwnsOne(u => u.Email, email =>
        {
            email.Property(e => e.Value)
                .HasColumnName("Email")
                .IsRequired()
                .HasMaxLength(256);
            email.HasIndex(e => e.Value).IsUnique();
        });

        builder.Property(u => u.PasswordHash).IsRequired();
        builder.Property(u => u.Role).HasConversion<string>();
        builder.Property(u => u.IsActive).HasDefaultValue(true);

        // Owned value object — RefreshToken
        builder.OwnsOne(u => u.ActiveRefreshToken, rt =>
        {
            rt.Property(r => r.Token).HasColumnName("RefreshToken").HasMaxLength(512);
            rt.Property(r => r.ExpiresAt).HasColumnName("RefreshTokenExpiry");
        });

        // Ignore domain events — not persisted
        builder.Ignore(u => u.DomainEvents);
    }
}
