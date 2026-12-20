using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Application.Sla;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Infrastructure.Persistence.Configurations;

// SLA policy table: one row per ticket priority, seeded with the PRD defaults through HasData so a migration inserts them.
public sealed class SlaPolicyConfiguration : IEntityTypeConfiguration<SlaPolicy>
{
    public void Configure(EntityTypeBuilder<SlaPolicy> builder)
    {
        builder.ToTable("SlaPolicies");

        builder.HasKey(policy => policy.Id);

        builder.Property(policy => policy.Priority)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(policy => policy.Priority)
            .IsUnique();

        builder.Property(policy => policy.FirstResponseHours)
            .IsRequired();

        builder.Property(policy => policy.ResolutionHours)
            .IsRequired();

        var seedRows = SlaDefaults.All
            .Select((row, index) => new SlaPolicy
            {
                Id = index + 1,
                Priority = row.Priority,
                FirstResponseHours = row.FirstResponseHours,
                ResolutionHours = row.ResolutionHours
            })
            .ToArray();

        builder.HasData(seedRows);
    }
}
