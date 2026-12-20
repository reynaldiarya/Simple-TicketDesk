using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;
using SimpleTicketDesk.Infrastructure.Identity;

namespace SimpleTicketDesk.Infrastructure.Persistence.Configurations;

// AuditLogs table mapping: immutable workflows history with readable snapshot values and optional System actor.
public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        builder.HasKey(log => log.Id);

        builder.Property(log => log.Action)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(log => log.ActorUserId)
            .HasMaxLength(450);

        builder.Property(log => log.OldValue)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(log => log.NewValue)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(log => log.CreatedAt)
            .IsRequired();

        builder.HasOne(log => log.Ticket)
            .WithMany(ticket => ticket.AuditLogs)
            .HasForeignKey(log => log.TicketId)
            .OnDelete(DeleteBehavior.Restrict);

        // Restrict deletes so removing an Identity user never erases who changed a ticket.
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(log => log.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Supports the chronological audit strip on a ticket detail page.
        builder.HasIndex(log => new { log.TicketId, log.CreatedAt, log.Id });

        // Supports the admin audit log page ordered newest first across all tickets.
        builder.HasIndex(log => new { log.CreatedAt, log.Id });

        // Match the Ticket soft-delete filter so logs of deleted tickets stay hidden from admin/API queries.
        builder.HasQueryFilter(log => !log.Ticket!.IsDeleted);
    }
}
