using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Kontrak input edit tiket pada Tahap 1; status belum bisa diubah karena state machine baru ada di Tahap 3.
public sealed class UpdateTicketRequest
{
    public int Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public int CategoryId { get; init; }

    public TicketPriority Priority { get; init; }
}
