using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Infrastructure.Persistence.Configurations;

// Teams table mapping; unique name keeps department references unambiguous.
public sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("Teams");

        builder.HasKey(team => team.Id);

        builder.Property(team => team.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(team => team.Name)
            .IsUnique();

        builder.Property(team => team.Description)
            .HasMaxLength(500);

        builder.Property(team => team.IsActive)
            .IsRequired();
    }
}
