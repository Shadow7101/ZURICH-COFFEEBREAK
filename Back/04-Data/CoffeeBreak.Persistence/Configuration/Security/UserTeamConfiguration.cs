using CoffeeBreak.Domain.Model.Entities.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace CoffeeBreak.Persistence.Configuration.Security;

public class UserTeamConfiguration : IEntityTypeConfiguration<UserTeam>
{
    public void Configure(EntityTypeBuilder<UserTeam> builder)
    {
        builder.ToTable("UserTeams");
        builder.HasKey(ut => new { ut.UserId, ut.TeamId });

        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.TeamId).IsRequired();

        builder.HasOne(x => x.Team).WithMany(x => x.Users).HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.User).WithMany(x => x.Teams).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.CreatedById).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnType("datetime").IsRequired();
        builder.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(CoffeeBreak.Domain.Model.Seed.Security.UserTeams);
    }
}
