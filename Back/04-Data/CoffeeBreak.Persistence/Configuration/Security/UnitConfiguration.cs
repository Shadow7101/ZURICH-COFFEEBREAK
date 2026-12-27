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

        builder.Property(x => x.Code).HasMaxLength(20);
        builder.Property(x => x.City).HasMaxLength(80);
        builder.Property(x => x.State).HasMaxLength(2);
        builder.HasIndex(x => x.Code).IsUnique().HasFilter("[Code] IS NOT NULL AND [IsDeleted] = 0");
        builder.HasOne(x => x.Manager).WithMany().HasForeignKey(x => x.ManagerId).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(CoffeeBreak.Domain.Model.Seed.Security.Units);
    }
}
