using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Infrastructure.Identity;

namespace SimpleTicketDesk.Infrastructure.Persistence.Configurations;

// Adds team membership to the Identity user table while keeping Identity's own mappings from base OnModelCreating intact.
public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.HasOne<Domain.Entities.Team>()
            .WithMany()
            .HasForeignKey(user => user.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(user => user.TeamId);
    }
}
