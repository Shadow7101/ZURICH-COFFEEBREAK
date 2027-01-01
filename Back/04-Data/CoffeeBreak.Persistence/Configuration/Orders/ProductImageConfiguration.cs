using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Orders;

public class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("ProductImages");
        builder.HasKey(x => x.ProductId);
        builder.Property(x => x.Content).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(20).IsRequired();
        builder.HasOne(x => x.Product).WithOne(x => x.Image).HasForeignKey<ProductImage>(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
