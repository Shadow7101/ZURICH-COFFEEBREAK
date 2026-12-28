using CoffeeBreak.Domain.Model.Entities.Location;
using CoffeeBreak.Domain.Model.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Location;

public class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> builder)
    {
        builder.ToTable("Countries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("CountryId").ValueGeneratedNever();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(2);
        builder.HasIndex(x => x.Code).IsUnique();

        builder.HasData(Locations.Countries);
    }
}

public class StateConfiguration : IEntityTypeConfiguration<State>
{
    public void Configure(EntityTypeBuilder<State> builder)
    {
        builder.ToTable("States");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("StateId").ValueGeneratedNever();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(2);
        builder.HasIndex(x => new { x.CountryId, x.Code }).IsUnique();
        builder.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(Locations.States);
    }
}
