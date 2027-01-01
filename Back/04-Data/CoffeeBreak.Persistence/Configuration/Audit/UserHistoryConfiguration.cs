using CoffeeBreak.Domain.Model.Entities.Audit;
using CoffeeBreak.Domain.Model.Entities.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoffeeBreak.Persistence.Configuration.Audit;

internal static class ChangeHistoryConfiguration
{
    public static void Configure<T>(EntityTypeBuilder<T> builder, string table, string recordColumn) where T : ChangeHistory
    {
        // O trigger precisa ser declarado: sem isso o EF usa OUTPUT, que o SQL Server recusa nessas tabelas.
        builder.ToTable(table, x => x.HasTrigger($"TR_{table}_SomenteLeitura"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName($"{typeof(T).Name}Id").ValueGeneratedNever();
        builder.Property(x => x.RecordId).HasColumnName(recordColumn);
        builder.Property(x => x.PreviousData).IsRequired();
        builder.Property(x => x.NewData).IsRequired();
        builder.Property(x => x.ChangedFields).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ChangedById).HasColumnName("ChangedBy");
        builder.HasOne(x => x.ChangedBy).WithMany().HasForeignKey(x => x.ChangedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.RecordId, x.Version }).IsUnique();
    }
}

public sealed class UserHistoryConfiguration : IEntityTypeConfiguration<UserHistory>
{
    public void Configure(EntityTypeBuilder<UserHistory> builder)
    {
        ChangeHistoryConfiguration.Configure(builder, "UserHistory", "UserId");
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.RecordId).OnDelete(DeleteBehavior.Restrict);
    }
}
