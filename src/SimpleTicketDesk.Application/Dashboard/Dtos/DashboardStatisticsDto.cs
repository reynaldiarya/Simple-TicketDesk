namespace SimpleTicketDesk.Application.Dashboard.Dtos;

// Aggregated counts for the admin dashboard; one SQL-side summary avoids loading ticket lists just to count them.
public sealed class DashboardStatisticsDto
{
    public int TotalTickets { get; init; }

    // Average first-response time in hours over tickets that have been responded to; null until at least one reply exists.
    public double? AverageFirstResponseHours { get; init; }

    public int OpenTickets { get; init; }

    public int InProgressTickets { get; init; }

    public int WaitingForCustomerTickets { get; init; }

    public int ResolvedTickets { get; init; }

    public int ClosedTickets { get; init; }

    public int UnassignedTickets { get; init; }

    public int SlaBreachedTickets { get; init; }

    public int LowPriorityTickets { get; init; }

    public int MediumPriorityTickets { get; init; }

    public int HighPriorityTickets { get; init; }

    public int UrgentPriorityTickets { get; init; }

    public int TotalUsers { get; init; }

    public int CustomerUsers { get; init; }

    public int AgentUsers { get; init; }

    public int AdminUsers { get; init; }

    public int TotalCategories { get; init; }

    public int ActiveCategories { get; init; }

    public int AuditLogCount { get; init; }

    // Average of submitted 1-5 survey ratings; null until the first survey is received.
    public double? AverageSatisfactionRating { get; init; }

    public int SurveyCount { get; init; }

    public DateTime GeneratedAtUtc { get; init; }
}
