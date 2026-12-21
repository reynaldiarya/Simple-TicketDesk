using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Identity;

namespace SimpleTicketDesk.Infrastructure.Persistence;

// DbContext is the EF Core gateway to PostgreSQL; inheriting IdentityDbContext adds the ASP.NET Core Identity tables (Laravel equivalent: Eloquent + auth tables).
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Ticket> Tickets => Set<Ticket>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<TicketComment> TicketComments => Set<TicketComment>();

    public DbSet<Attachment> Attachments => Set<Attachment>();

    public DbSet<SlaPolicy> SlaPolicies => Set<SlaPolicy>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<CannedResponse> CannedResponses => Set<CannedResponse>();

    public DbSet<SatisfactionSurvey> SatisfactionSurveys => Set<SatisfactionSurvey>();

    public DbSet<Team> Teams => Set<Team>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Entity configurations live per class under Configurations so OnModelCreating stays compact.
        // Identity base mappings run first; our explicit configurations then add application columns/relationships to Identity entities.
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
