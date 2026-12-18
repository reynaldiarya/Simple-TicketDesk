using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Read model ringan untuk tabel daftar tiket; hanya kolom yang ditampilkan agar query tidak menarik deskripsi.
public sealed class TicketListItemDto
{
    public int Id { get; init; }

    public string TicketNumber { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string CategoryName { get; init; } = string.Empty;

    public TicketPriority Priority { get; init; }

    public TicketStatus Status { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}
