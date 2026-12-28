using CoffeeBreak.Domain.Model.Entities.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Security;

public class UserUnitConfiguration : IEntityTypeConfiguration<UserUnit>
{
    public void Configure(EntityTypeBuilder<UserUnit> builder)
    {
        builder.ToTable("UserUnits");
        builder.HasKey(ut => new { ut.UserId, ut.UnitId });

        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.UnitId).IsRequired();

        builder.HasOne(x => x.Unit).WithMany(x => x.Users).HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.User).WithMany(x => x.Units).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.CreatedById).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(CoffeeBreak.Domain.Model.Seed.Security.UserUnits);
    }
}
