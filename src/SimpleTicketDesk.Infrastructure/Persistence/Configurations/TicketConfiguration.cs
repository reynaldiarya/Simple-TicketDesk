using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Domain.Entities;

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

        builder.HasOne(ticket => ticket.Category)
            .WithMany(category => category.Tickets)
            .HasForeignKey(ticket => ticket.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Composite index follows list ordering: newest first, then id as a stable tie-breaker.
        builder.HasIndex(ticket => new { ticket.CreatedAt, ticket.Id });

        // Global query filter = Laravel SoftDeletes global scope equivalent; deleted tickets are excluded from normal queries.
        builder.HasQueryFilter(ticket => !ticket.IsDeleted);
    }
}
