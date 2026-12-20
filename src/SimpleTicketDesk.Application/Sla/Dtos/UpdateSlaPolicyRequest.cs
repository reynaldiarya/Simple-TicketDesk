using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Sla.Dtos;

// Input for updating one priority's SLA targets; mutable properties let MVC form binding populate it directly.
public sealed class UpdateSlaPolicyRequest
{
    public TicketPriority Priority { get; set; }

    public double FirstResponseHours { get; set; }

    public double ResolutionHours { get; set; }
}
