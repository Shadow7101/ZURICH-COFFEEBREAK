using CoffeeBreak.Domain.Model.Entities.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Users;

public sealed class UserTokenConfiguration : IEntityTypeConfiguration<UserToken>
{
    public void Configure(EntityTypeBuilder<UserToken> builder)
    {
        builder.ToTable("UserTokens");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("UserTokenId");

        builder.Property(x => x.Type).HasConversion<byte>().IsRequired();
        builder.Property(x => x.TokenHash).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.Property(x => x.CsrfToken).HasMaxLength(64).IsUnicode(false);
        builder.Property(x => x.LastUsedAt).HasColumnType("datetime2");
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.ExpiresAt).HasColumnType("datetime2").IsRequired();
        builder.Property(x => x.RevokedAt).HasColumnType("datetime2");
        builder.Property(x => x.FailedAttempts).HasDefaultValue(0).IsRequired();
        builder.Property(x => x.CreatedByIp).HasMaxLength(45);

        builder.HasIndex(x => x.TokenHash);
        builder.HasIndex(x => new { x.UserId, x.Type, x.RevokedAt });

        builder.HasOne(x => x.User)
            .WithMany(x => x.Tokens)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
