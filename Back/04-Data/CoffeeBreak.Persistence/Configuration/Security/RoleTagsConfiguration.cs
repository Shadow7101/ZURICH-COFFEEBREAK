using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Persistence.Configuration.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Security;

public sealed class RoleTagsConfiguration : IEntityTypeConfiguration<RoleTags>
{
    public void Configure(EntityTypeBuilder<RoleTags> builder)
    {
        EntityConfiguration.Configure(builder, "RoleTags");
        // O mesmo nome de coluna usado no vínculo.
        builder.Property(x => x.Id).HasColumnName("RoleTagId");
        builder.Property(x => x.Name).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Color).HasMaxLength(20).IsRequired().HasDefaultValue("primary");
        builder.HasIndex(x => x.Name).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

public sealed class RoleRoleTagsConfiguration : IEntityTypeConfiguration<RoleRoleTags>
{
    public void Configure(EntityTypeBuilder<RoleRoleTags> builder)
    {
        builder.ToTable("RoleRoleTags");
        builder.HasKey(x => new { x.RoleId, x.RoleTagId });
        builder.HasOne(x => x.Role).WithMany(x => x.RoleTags).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RoleTags).WithMany(x => x.Roles).HasForeignKey(x => x.RoleTagId).OnDelete(DeleteBehavior.Restrict);
    }
}
