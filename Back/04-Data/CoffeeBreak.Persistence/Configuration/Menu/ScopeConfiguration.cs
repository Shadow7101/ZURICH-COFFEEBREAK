using CoffeeBreak.Domain.Model.Entities.Menu;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Menu;


public class ScopeConfiguration : IEntityTypeConfiguration<Scope>
{
    public void Configure(EntityTypeBuilder<Scope> builder)
    {
        builder.ToTable("Scopes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName($"ScopeId").ValueGeneratedNever();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Description).IsRequired(false).HasMaxLength(256);

        builder.HasData(CoffeeBreak.Domain.Model.Seed.Menus.Scopes);
    }
}
