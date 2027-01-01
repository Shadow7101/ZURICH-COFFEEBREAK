using CoffeeBreak.Domain.Model.Entities.Audit;
using CoffeeBreak.Persistence.Auditing;
using CoffeeBreak.Domain.Model.Entities.Location;
using CoffeeBreak.Domain.Model.Entities.Calendar;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using CoffeeBreak.Domain.Model.Entities.Menu;
using CoffeeBreak.Domain.Model.Entities.Security;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>
    /// Toda gravação pelo EF passa por aqui: o histórico entra junto com a alteração, na mesma transação.
    /// ExecuteUpdate e SQL direto não passam e não podem alterar campos monitorados.
    /// </summary>
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var history = await ChangeRecorder.Record(this, cancellationToken);
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch
        {
            // Nada foi gravado: o histórico desta tentativa não pode sobrar para a próxima.
            foreach (var entry in history)
                Entry(entry).State = EntityState.Detached;
            throw;
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
        => SaveChangesAsync(acceptAllChangesOnSuccess).GetAwaiter().GetResult();

    public DbSet<UserHistory> UserHistory => Set<UserHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
        modelBuilder.HasSequence<int>("OrderNumbers").StartsAt(1).IncrementsBy(1);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    #region [Coffee Break]
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierUnit> SupplierUnits => Set<SupplierUnit>();
    public DbSet<Approver> Approvers => Set<Approver>();
    public DbSet<EventLocation> EventLocations => Set<EventLocation>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ProductImport> ProductImports => Set<ProductImport>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderApprovalHistory> OrderApprovalHistory => Set<OrderApprovalHistory>();
    #endregion


    #region [Location]
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<State> States => Set<State>();
    #endregion

    #region [Menu]
    public DbSet<Module> Modules => Set<Module>();
    public DbSet<Privilege> Privileges => Set<Privilege>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<Scope> Scopes => Set<Scope>();
    public DbSet<SecurityAction> SecurityActions => Set<SecurityAction>();

    #endregion 

    #region [Security]
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RoleTags> RoleTags => Set<RoleTags>();
    public DbSet<RoleRoleTags> RoleRoleTags => Set<RoleRoleTags>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserTeam> UserTeams => Set<UserTeam>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();
    public DbSet<UserUnit> UserUnits => Set<UserUnit>();
    #endregion 
}
