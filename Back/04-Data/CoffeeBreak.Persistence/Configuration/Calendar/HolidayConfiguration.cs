using CoffeeBreak.Domain.Model.Entities.Calendar;
using CoffeeBreak.Persistence.Configuration.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Calendar;

public class HolidayConfiguration : IEntityTypeConfiguration<Holiday>
{
    public void Configure(EntityTypeBuilder<Holiday> builder)
    {
        EntityConfiguration.Configure(builder, "Holidays");
        builder.Property(x => x.Name).HasMaxLength(80).IsRequired();
        builder.HasIndex(x => x.Date).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}
