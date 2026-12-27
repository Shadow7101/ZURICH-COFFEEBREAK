using CoffeeBreak.Domain.Model.Entities.Location;
using CoffeeBreak.Domain.Model.Entities.Menu;
using CoffeeBreak.Domain.Model.Entities.Security;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);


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
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserTeam> UserTeams => Set<UserTeam>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();
    public DbSet<UserUnit> UserUnits => Set<UserUnit>();
    #endregion 
}
