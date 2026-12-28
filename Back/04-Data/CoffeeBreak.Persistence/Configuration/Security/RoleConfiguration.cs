using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Persistence.Configuration.Generic;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Configuration.Security;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Role> builder)
    {
        EntityConfiguration.ConfigureCatalog(builder, "Roles");
        builder.HasIndex(x => new { x.Name }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.Property(x => x.IsSystem).IsRequired();
        // Role.Users é um muitos-para-muitos que passa por UserRoles.
        builder.HasMany(x => x.Users).WithMany().UsingEntity<UserRole>(
            r => r.HasOne(x => x.User).WithMany(x => x.Roles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict),
            l => l.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict));

        builder.HasData(CoffeeBreak.Domain.Model.Seed.Security.Roles);
    }
}