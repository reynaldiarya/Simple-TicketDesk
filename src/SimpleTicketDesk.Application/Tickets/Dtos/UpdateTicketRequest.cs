using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Ticket edit input contract for Stage 1; status cannot change here because the state machine arrives in Stage 3.
public sealed class UpdateTicketRequest
{
    public int Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public int CategoryId { get; init; }

    public TicketPriority Priority { get; init; }
}
