using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Input contract for a manual status transition; TicketService validates actor and state machine rules.
public sealed class ChangeTicketStatusRequest
{
    public int TicketId { get; init; }

    public TicketStatus NewStatus { get; init; }
}
