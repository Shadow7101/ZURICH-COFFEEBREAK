using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Persistence.Configuration.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Security;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public static readonly DateTime CreatedAt = new(2026, 11, 22, 0, 0, 0, DateTimeKind.Utc);
    public static readonly Guid AdminUserId = CoffeeBreak.Domain.Model.Seed.Security.Users[0].Id;

    public void Configure(EntityTypeBuilder<User> builder)
    {
        EntityConfiguration.Configure(builder, "Users");
        builder.Property(x => x.FirstName).HasMaxLength(80).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(120).IsRequired();
        // O e-mail identifica a conta e nunca muda: o EF recusa qualquer alteração depois da criação.
        builder.Property(x => x.Email).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Property(x => x.Position).HasMaxLength(80).IsRequired();
        builder.Property(x => x.MobilePhone).HasMaxLength(20);
        builder.Property(x => x.Cpf).HasMaxLength(11);
        builder.Property(x => x.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(x => x.MustChangePassword).HasDefaultValue(false).IsRequired();
        builder.Property(x => x.FailedLoginAttempts).HasDefaultValue(0).IsRequired();
        builder.Property(x => x.LockoutEnd).HasColumnType("datetime");
        builder.Property(x => x.LastLoginAt).HasColumnType("datetime");
        builder.Property(x => x.SecurityStamp).IsRequired().HasDefaultValueSql("NEWID()");
        builder.Ignore(x => x.FullName);
        builder.HasIndex(x => x.Email).IsUnique().HasFilter("[IsDeleted] = 0");


        builder.HasData(CoffeeBreak.Domain.Model.Seed.Security.Users);
    }
}