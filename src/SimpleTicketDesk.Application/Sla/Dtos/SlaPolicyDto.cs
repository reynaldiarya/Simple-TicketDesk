using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Sla.Dtos;

// Read model for the admin SLA policy screen so views never touch EF entities directly.
public sealed class SlaPolicyDto
{
    public int Id { get; init; }

    public TicketPriority Priority { get; init; }

    public double FirstResponseHours { get; init; }

    public double ResolutionHours { get; init; }
}
