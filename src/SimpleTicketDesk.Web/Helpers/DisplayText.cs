using System.Globalization;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Web.Helpers;

// Badge label and tone helper so views avoid repeated enum branching; presentation only, not business rules.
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

    public static string ToFileSize(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0.#} KB", bytes / 1024d);
        }

        return string.Format(CultureInfo.InvariantCulture, "{0:0.##} MB", bytes / (1024d * 1024d));
    }

    public static string ToExtensionList(IEnumerable<string> extensions)
    {
        return string.Join(", ", extensions.Select(extension =>
        {
            var normalized = extension.Trim().ToLowerInvariant();
            return normalized.StartsWith('.') ? normalized : "." + normalized;
        }));
    }
}
