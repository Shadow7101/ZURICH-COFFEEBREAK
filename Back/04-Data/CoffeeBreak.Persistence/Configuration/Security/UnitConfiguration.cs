using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Persistence.Configuration.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Security;

public class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    public void Configure(EntityTypeBuilder<Unit> builder)
    {
        EntityConfiguration.ConfigureCatalog(builder, "BusinessUnits");
        builder.HasIndex(x => new { x.Name }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasData(CoffeeBreak.Domain.Model.Seed.Security.Units);
    }
}
