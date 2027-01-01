using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using CoffeeBreak.Persistence.Configuration.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Orders;

public class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        EntityConfiguration.Configure(builder, "Brands");
        builder.Property(x => x.Name).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(255);
        builder.HasIndex(x => x.Name).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        EntityConfiguration.Configure(builder, "Categories");
        builder.Property(x => x.Name).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(255);
        builder.HasIndex(x => x.Name).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        EntityConfiguration.Configure(builder, "Suppliers");
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.LegalName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Cnpj).HasMaxLength(14).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.Email).HasMaxLength(254).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.HasIndex(x => x.Cnpj).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

public class SupplierUnitConfiguration : IEntityTypeConfiguration<SupplierUnit>
{
    public void Configure(EntityTypeBuilder<SupplierUnit> builder)
    {
        builder.ToTable("SupplierUnits");
        builder.HasKey(x => new { x.SupplierId, x.UnitId });
        builder.Property(x => x.CreatedAt).HasColumnType("datetime");
        builder.HasOne(x => x.Supplier).WithMany(x => x.Units).HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Unit).WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ApproverConfiguration : IEntityTypeConfiguration<Approver>
{
    public void Configure(EntityTypeBuilder<Approver> builder)
    {
        builder.ToTable("Approvers");
        builder.HasKey(x => new { x.SupplierId, x.UserId });
        builder.Property(x => x.CreatedAt).HasColumnType("datetime");
        builder.HasOne(x => x.Supplier).WithMany(x => x.Approvers).HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
    }
}

public class EventLocationConfiguration : IEntityTypeConfiguration<EventLocation>
{
    public void Configure(EntityTypeBuilder<EventLocation> builder)
    {
        EntityConfiguration.Configure(builder, "EventLocations");
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Number).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Complement).HasMaxLength(200);
        builder.Property(x => x.City).HasMaxLength(80).IsRequired();
        builder.HasIndex(x => new { x.UnitId, x.Name }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasOne(x => x.Unit).WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.State).WithMany().HasForeignKey(x => x.StateId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        EntityConfiguration.Configure(builder, "Products");
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.SupplierId, x.Name }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.SupplierId, x.IsActive });
        builder.HasOne(x => x.Supplier).WithMany(x => x.Products).HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Brand).WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProductImportConfiguration : IEntityTypeConfiguration<ProductImport>
{
    public void Configure(EntityTypeBuilder<ProductImport> builder)
    {
        builder.ToTable("ProductImports");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("ProductImportId");
        builder.Property(x => x.CreatedAt).HasColumnType("datetime");
        builder.Property(x => x.AppliedAt).HasColumnType("datetime");
        builder.Property(x => x.FileName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.FileHash).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => new { x.SupplierId, x.FileHash });
        builder.HasIndex(x => new { x.SupplierId, x.AppliedAt });
        builder.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
    }
}

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        EntityConfiguration.Configure(builder, "Orders");
        builder.Property(x => x.Number).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.CancellationReason).HasMaxLength(2000);
        builder.Property(x => x.EventStartTime).HasColumnType("time(0)");
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.SubmittedAt).HasColumnType("datetime");
        builder.Property(x => x.CancelledAt).HasColumnType("datetime");
        builder.HasIndex(x => x.Number).IsUnique();
        builder.HasIndex(x => new { x.Status, x.UnitId });
        builder.HasIndex(x => new { x.SupplierId, x.Status });
        builder.HasIndex(x => new { x.CreatedById, x.CreatedAt });
        builder.HasOne(x => x.Unit).WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Team).WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.EventLocation).WithMany().HasForeignKey(x => x.EventLocationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CancelledBy).WithMany().HasForeignKey(x => x.CancelledById).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ClonedFromOrder).WithMany().HasForeignKey(x => x.ClonedFromOrderId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        EntityConfiguration.Configure(builder, "OrderItems");
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.TotalPrice).HasPrecision(18, 2);
        builder.Property(x => x.ProductName).HasMaxLength(150);
        builder.HasIndex(x => new { x.OrderId, x.ProductId }).IsUnique();
        builder.HasOne(x => x.Order).WithMany(x => x.Items).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class OrderApprovalHistoryConfiguration : IEntityTypeConfiguration<OrderApprovalHistory>
{
    public void Configure(EntityTypeBuilder<OrderApprovalHistory> builder)
    {
        builder.ToTable("OrderApprovalHistory");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("OrderApprovalHistoryId");
        builder.Property(x => x.Reason).HasMaxLength(2000);
        builder.Property(x => x.OccurredAt).HasColumnType("datetime");
        builder.HasIndex(x => new { x.OrderId, x.OccurredAt });
        builder.HasOne(x => x.Order).WithMany(x => x.History).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ActorUser).WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
