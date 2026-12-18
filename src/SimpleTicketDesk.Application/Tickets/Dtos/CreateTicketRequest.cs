using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Kontrak input pembuatan tiket dari Web menuju service; status awal selalu ditentukan service (Open).
public sealed class CreateTicketRequest
{
    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public int CategoryId { get; init; }

    public TicketPriority Priority { get; init; }
}
