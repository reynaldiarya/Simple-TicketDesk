using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Identity;

namespace SimpleTicketDesk.Infrastructure.Persistence.Configurations;

// SatisfactionSurveys mapping: a unique TicketId index guarantees at most one rating per ticket.
public sealed class SatisfactionSurveyConfiguration : IEntityTypeConfiguration<SatisfactionSurvey>
{
    public void Configure(EntityTypeBuilder<SatisfactionSurvey> builder)
    {
        builder.ToTable("SatisfactionSurveys");

        builder.HasKey(survey => survey.Id);

        builder.Property(survey => survey.CustomerUserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(survey => survey.Rating)
            .IsRequired();

        builder.Property(survey => survey.Comment)
            .HasMaxLength(1000);

        builder.Property(survey => survey.SubmittedAt)
            .IsRequired();

        builder.HasOne(survey => survey.Ticket)
            .WithMany()
            .HasForeignKey(survey => survey.TicketId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(survey => survey.TicketId)
            .IsUnique();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(survey => survey.CustomerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Mirrors the Ticket soft-delete filter so surveys on deleted tickets never reach reports or detail pages.
        builder.HasQueryFilter(survey => !survey.Ticket!.IsDeleted);
    }
}
