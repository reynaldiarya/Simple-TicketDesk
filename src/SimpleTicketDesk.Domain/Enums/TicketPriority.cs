namespace SimpleTicketDesk.Domain.Enums;

// Ordered values support priority comparison and escalation in the upcoming SLA stage.
public enum TicketPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Urgent = 4
}
