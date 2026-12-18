using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Infrastructure.Persistence;

// DbContext is the EF Core gateway to PostgreSQL; the Laravel equivalent is Eloquent plus the database connection.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Ticket> Tickets => Set<Ticket>();

    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Entity configurations live per class under Configurations so OnModelCreating stays compact.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
