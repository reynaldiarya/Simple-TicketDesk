using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Identity;

namespace SimpleTicketDesk.Infrastructure.Persistence.Configurations;

// Tickets table mapping, including list-query indexes and the soft-delete global query filter.
public sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("Tickets");

        builder.HasKey(ticket => ticket.Id);

        builder.Property(ticket => ticket.TicketNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(ticket => ticket.TicketNumber)
            .IsUnique();

        builder.Property(ticket => ticket.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(ticket => ticket.Description)
            .IsRequired();

        // Store enums as strings so values are easy to read during learning and manual database inspection.
        builder.Property(ticket => ticket.Status)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(ticket => ticket.Priority)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(ticket => ticket.CreatedAt)
            .IsRequired();

        builder.Property(ticket => ticket.UpdatedAt)
            .IsRequired();

        builder.Property(ticket => ticket.IsSlaBreached)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(ticket => ticket.FirstResponseDueAt);

        builder.Property(ticket => ticket.ResolutionDueAt);

        builder.Property(ticket => ticket.FirstRespondedAt);

        builder.Property(ticket => ticket.ResolvedAt);

        builder.Property(ticket => ticket.SlaBreachedAt);

        builder.HasOne(ticket => ticket.Category)
            .WithMany(category => category.Tickets)
            .HasForeignKey(ticket => ticket.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ticket => ticket.Team)
            .WithMany(team => team.Tickets)
            .HasForeignKey(ticket => ticket.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(ticket => ticket.TeamId);

        builder.Property(ticket => ticket.CreatedByUserId)
            .HasMaxLength(450);

        builder.Property(ticket => ticket.AssignedAgentId)
            .HasMaxLength(450);

        // Restrict deletes so removing an Identity user never silently orphans or removes ticket history.
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(ticket => ticket.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(ticket => ticket.AssignedAgentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(ticket => ticket.CreatedByUserId);

        builder.HasIndex(ticket => ticket.AssignedAgentId);

        // Composite index follows list ordering: newest first, then id as a stable tie-breaker.
        builder.HasIndex(ticket => new { ticket.CreatedAt, ticket.Id });

        // Partial filters used by the Stage 4 automation scanner stay efficient as ticket volume grows.
        builder.HasIndex(ticket => new { ticket.Status, ticket.IsSlaBreached, ticket.ResolutionDueAt });
        builder.HasIndex(ticket => new { ticket.Status, ticket.ResolvedAt });

        // Global query filter = Laravel SoftDeletes global scope equivalent; deleted tickets are excluded from normal queries.
        builder.HasQueryFilter(ticket => !ticket.IsDeleted);
    }
}
