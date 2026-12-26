using CoffeeBreak.Domain.Model.Entities.Menu;
using CoffeeBreak.Persistence.Configuration.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Menu;

public class ModuleConfiguration : IEntityTypeConfiguration<Module>
{
    public void Configure(EntityTypeBuilder<Module> builder)
    {
        EntityConfiguration.ConfigureCatalog(builder, "Modules");
        builder.Property(x => x.Icon).HasMaxLength(50).IsRequired();
        builder.Property(x => x.DisplayOrder).IsRequired();

        builder.HasData(CoffeeBreak.Domain.Model.Seed.Menus.Modules);
    }
}
