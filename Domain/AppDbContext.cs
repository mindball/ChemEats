using System.Diagnostics;
using Domain.Entities;
using Domain.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Domain;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public DbSet<Meal> Meals => Set<Meal>();
    public DbSet<MealOrder> MealOrders => Set<MealOrder>();
    public DbSet<Menu> Menus => Set<Menu>();
    public DbSet<MenuReminderLog> MenuReminderLogs => Set<MenuReminderLog>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<OtherObligation> OtherObligations => Set<OtherObligation>();
    public DbSet<ObligationType> ObligationTypes => Set<ObligationType>();
    public DbSet<EmployeeObligationIdentifier> EmployeeObligationIdentifiers => Set<EmployeeObligationIdentifier>();

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        
        modelBuilder.Entity<MealOrder>()
            .HasQueryFilter(m => !m.IsDeleted);
        
        modelBuilder.Entity<Menu>()
            .HasQueryFilter(m => !m.IsDeleted);

        modelBuilder.Entity<OtherObligation>()
            .HasQueryFilter(o => !o.IsDeleted);

        modelBuilder.Entity<ObligationType>()
            .HasQueryFilter(t => !t.IsDeleted);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
#if DEBUG
        // Logs query parameters (personal data), so it must never reach a Release build.
        optionsBuilder
            .EnableSensitiveDataLogging()
            .LogTo(msg => Debug.WriteLine(msg));
#endif
        base.OnConfiguring(optionsBuilder);
    }
}