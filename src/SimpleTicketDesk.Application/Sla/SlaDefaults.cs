using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Sla;

// Default SLA hours per priority for first response and resolution; also used to seed the table.
public static class SlaDefaults
{
    public static readonly IReadOnlyList<(TicketPriority Priority, double FirstResponseHours, double ResolutionHours)>
        All =
        [
            (TicketPriority.Low, 24, 72),
            (TicketPriority.Medium, 8, 48),
            (TicketPriority.High, 4, 24),
            (TicketPriority.Urgent, 1, 8)
        ];

    public static (double FirstResponseHours, double ResolutionHours) For(TicketPriority priority)
    {
        foreach (var policy in All)
        {
            if (policy.Priority == priority)
            {
                return (policy.FirstResponseHours, policy.ResolutionHours);
            }
        }

        return (8, 48);
    }
}