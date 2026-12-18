using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Web.Helpers;

// Helper label & tone badge agar view tidak dipenuhi percabangan enum; hanya presentasi, bukan aturan bisnis.
public static class DisplayText
{
    public static string ToLabel(this TicketStatus status) => status switch
    {
        TicketStatus.Open => "Open",
        TicketStatus.InProgress => "In Progress",
        TicketStatus.WaitingForCustomer => "Waiting for Customer",
        TicketStatus.Resolved => "Resolved",
        TicketStatus.Closed => "Closed",
        _ => status.ToString()
    };

    public static string ToBadgeClass(this TicketStatus status) => status switch
    {
        TicketStatus.Open => "badge--info",
        TicketStatus.InProgress => "badge--primary",
        TicketStatus.WaitingForCustomer => "badge--warning",
        TicketStatus.Resolved => "badge--success",
        TicketStatus.Closed => string.Empty,
        _ => string.Empty
    };

    public static string ToLabel(this TicketPriority priority) => priority switch
    {
        TicketPriority.Low => "Low",
        TicketPriority.Medium => "Medium",
        TicketPriority.High => "High",
        TicketPriority.Urgent => "Urgent",
        _ => priority.ToString()
    };

    public static string ToBadgeClass(this TicketPriority priority) => priority switch
    {
        TicketPriority.Low => string.Empty,
        TicketPriority.Medium => "badge--info",
        TicketPriority.High => "badge--warning",
        TicketPriority.Urgent => "badge--danger",
        _ => string.Empty
    };
}
