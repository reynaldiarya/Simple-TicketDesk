using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Infrastructure.Persistence.Configurations;

// Attachments table mapping: metadata lives in PostgreSQL while the bytes live outside wwwroot.
public sealed class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable("Attachments");

        builder.HasKey(attachment => attachment.Id);

        builder.Property(attachment => attachment.FileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(attachment => attachment.StoredPath)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(attachment => attachment.ContentType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(attachment => attachment.SizeBytes)
            .IsRequired();

        builder.Property(attachment => attachment.CreatedAt)
            .IsRequired();

        builder.HasOne(attachment => attachment.Ticket)
            .WithMany(ticket => ticket.Attachments)
            .HasForeignKey(attachment => attachment.TicketId)
            .OnDelete(DeleteBehavior.Restrict);

        // CommentId is optional: ticket-level files have no comment, comment files do.
        builder.HasOne(attachment => attachment.Comment)
            .WithMany(comment => comment.Attachments)
            .HasForeignKey(attachment => attachment.CommentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(attachment => attachment.TicketId);

        builder.HasIndex(attachment => attachment.CommentId);

        // Attachments of soft-deleted tickets disappear together with the ticket, matching the comments filter.
        builder.HasQueryFilter(attachment => !attachment.Ticket!.IsDeleted);
    }
}
