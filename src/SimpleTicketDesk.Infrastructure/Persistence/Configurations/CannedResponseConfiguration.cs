using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Infrastructure.Persistence.Configurations;

// CannedResponses table mapping; unique title keeps templates easy to find for the reply picker.
public sealed class CannedResponseConfiguration : IEntityTypeConfiguration<CannedResponse>
{
    public void Configure(EntityTypeBuilder<CannedResponse> builder)
    {
        builder.ToTable("CannedResponses");

        builder.HasKey(response => response.Id);

        builder.Property(response => response.Title)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(response => response.Title)
            .IsUnique();

        builder.Property(response => response.Body)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(response => response.IsActive)
            .IsRequired();

        builder.Property(response => response.CreatedAt)
            .IsRequired();

        builder.Property(response => response.UpdatedAt)
            .IsRequired();
    }
}
