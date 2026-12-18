using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Infrastructure.Persistence.Configurations;

// Mapping tabel Tickets termasuk index untuk query daftar dan global query filter soft delete.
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

        // Enum disimpan sebagai string agar nilai di database mudah dibaca saat belajar/inspeksi manual.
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

        // Index komposit mengikuti urutan daftar: terbaru dulu, lalu id sebagai tie-breaker stabil.
        builder.HasIndex(ticket => new { ticket.CreatedAt, ticket.Id });

        // Global query filter = padanan SoftDeletes global scope di Laravel; tiket terhapus tidak ikut query biasa.
        builder.HasQueryFilter(ticket => !ticket.IsDeleted);
    }
}
