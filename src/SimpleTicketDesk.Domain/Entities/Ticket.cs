using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Domain.Entities;

// Entity inti tiket; field pembuat/agent/SLA menyusul di tahap 2-4 agar model tidak berisi kolom kosong lebih awal.
public class Ticket
{
    public int Id { get; set; }

    public string TicketNumber { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public TicketStatus Status { get; set; } = TicketStatus.Open;

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    // Soft delete: data tetap ada untuk histori, tetapi query global filter menyembunyikannya dari daftar/detail.
    public bool IsDeleted { get; set; }
}
