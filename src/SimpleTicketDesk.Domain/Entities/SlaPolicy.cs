using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Domain.Entities;

// Priority-based SLA targets (PRD 7.5); hours are fractional so admins can tune them to business needs.
public class SlaPolicy
{
    public int Id { get; set; }

    public TicketPriority Priority { get; set; }

    public double FirstResponseHours { get; set; }

    public double ResolutionHours { get; set; }
}
