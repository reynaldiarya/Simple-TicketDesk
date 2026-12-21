using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Infrastructure.Persistence.Configurations;

// Categories table mapping; the unique name index enforces consistency at the database level, not only in the UI.
public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        builder.HasKey(category => category.Id);

        builder.Property(category => category.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(category => category.Name)
            .IsUnique();

        builder.Property(category => category.IsActive)
            .IsRequired();

        builder.HasOne(category => category.Team)
            .WithMany(team => team.Categories)
            .HasForeignKey(category => category.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(category => category.TeamId);
    }
}
