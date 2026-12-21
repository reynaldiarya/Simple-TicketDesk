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

    public static string ToLabel(this AuditAction action) => action switch
    {
        AuditAction.StatusChanged => "Status changed",
        AuditAction.AssignmentChanged => "Assignment changed",
        AuditAction.PriorityChanged => "Priority changed",
        _ => action.ToString()
    };

    public static string ToBadgeClass(this AuditAction action) => action switch
    {
        AuditAction.StatusChanged => "badge--info",
        AuditAction.AssignmentChanged => "badge--primary",
        AuditAction.PriorityChanged => "badge--warning",
        _ => string.Empty
    };

    // Compact duration label for dashboard averages; null means no measured samples yet.
    public static string ToAverageDurationLabel(this double? hours)
    {
        if (hours is not { } value || double.IsNaN(value) || double.IsInfinity(value) || value < 0)
        {
            return "No data";
        }

        if (value < 1)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0} min", Math.Round(value * 60));
        }

        var duration = TimeSpan.FromHours(value);
        return duration.TotalDays >= 1
            ? string.Format(CultureInfo.InvariantCulture, "{0}d {1}h", (int)duration.TotalDays, duration.Hours)
            : string.Format(CultureInfo.InvariantCulture, "{0}h {1}m", (int)duration.TotalHours, duration.Minutes);
    }

    public static string ToAverageRatingLabel(this double? rating)
    {
        if (rating is not { } value || double.IsNaN(value) || double.IsInfinity(value) || value < 1)
        {
            return "No data";
        }

        return string.Format(CultureInfo.InvariantCulture, "{0:0.0} / 5", value);
    }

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
