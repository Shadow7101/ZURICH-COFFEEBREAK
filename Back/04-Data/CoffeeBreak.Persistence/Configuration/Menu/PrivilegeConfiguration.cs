using CoffeeBreak.Domain.Model.Entities.Menu;
using CoffeeBreak.Persistence.Configuration.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Menu;


public class PrivilegeConfiguration : IEntityTypeConfiguration<Privilege>
{
    public void Configure(EntityTypeBuilder<Privilege> builder)
    {
        EntityConfiguration.Configure(builder, "Privileges");
        builder.HasIndex(x => new { x.RoleId, x.ResourceId, x.SecurityActionId }).IsUnique();

        builder.Property(x => x.RoleId).IsRequired();
        builder.HasOne(x => x.Role).WithMany(x => x.Privileges).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.ResourceId).IsRequired();
        builder.HasOne(x => x.Resource).WithMany().HasForeignKey(x => x.ResourceId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.SecurityActionId).IsRequired();
        builder.HasOne(x => x.SecurityAction).WithMany().HasForeignKey(x => x.SecurityActionId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.ScopeId).IsRequired();
        builder.HasOne(x => x.Scope).WithMany().HasForeignKey(x => x.ScopeId).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(CoffeeBreak.Domain.Model.Seed.Menus.Privileges);
    }
}
