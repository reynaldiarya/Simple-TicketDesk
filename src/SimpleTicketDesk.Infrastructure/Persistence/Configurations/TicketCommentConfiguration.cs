using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Identity;

namespace SimpleTicketDesk.Infrastructure.Persistence.Configurations;

// TicketComments table mapping: comments belong to a ticket and an Identity user; internal notes are a column filter.
public sealed class TicketCommentConfiguration : IEntityTypeConfiguration<TicketComment>
{
    public void Configure(EntityTypeBuilder<TicketComment> builder)
    {
        builder.ToTable("TicketComments");

        builder.HasKey(comment => comment.Id);

        builder.Property(comment => comment.AuthorUserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(comment => comment.Body)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(comment => comment.IsInternal)
            .IsRequired();

        builder.Property(comment => comment.CreatedAt)
            .IsRequired();

        builder.HasOne(comment => comment.Ticket)
            .WithMany(ticket => ticket.Comments)
            .HasForeignKey(comment => comment.TicketId)
            .OnDelete(DeleteBehavior.Restrict);

        // Restrict deletes so removing an Identity user never destroys ticket conversation history.
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(comment => comment.AuthorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Supports chronological conversation queries for a single ticket.
        builder.HasIndex(comment => new { comment.TicketId, comment.CreatedAt, comment.Id });

        // Match the Ticket soft-delete filter so comments on deleted tickets are never returned by any query.
        builder.HasQueryFilter(comment => !comment.Ticket!.IsDeleted);
    }
}
