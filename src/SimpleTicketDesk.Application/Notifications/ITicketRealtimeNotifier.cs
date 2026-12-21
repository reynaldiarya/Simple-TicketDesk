namespace SimpleTicketDesk.Application.Notifications;

// Lightweight realtime payload pushed to connected staff or customers; never carries comment bodies or internal notes.
public sealed record TicketRealtimeNotification(
    string Kind,
    int TicketId,
    string TicketNumber,
    string Title,
    string Message,
    DateTime OccurredAtUtc)
{
    public const string TicketCreated = "ticket-created";

    public const string TicketStatusChanged = "ticket-status";

    public const string TicketCommentAdded = "ticket-comment";

    public const string TicketAssigned = "ticket-assigned";
}

// Application port for realtime delivery (the Laravel broadcasting equivalent); implemented with SignalR in the Web layer.
public interface ITicketRealtimeNotifier
{
    // Agents and admins watch the staff feed: team-routed tickets notify that team plus admins, general tickets notify all staff.
    Task NotifyStaffAsync(
        TicketRealtimeNotification notification,
        int? teamId = null,
        CancellationToken cancellationToken = default);

    // Direct delivery to specific user connections such as the ticket creator or the assigned agent.
    Task NotifyUsersAsync(
        IEnumerable<string> userIds,
        TicketRealtimeNotification notification,
        CancellationToken cancellationToken = default);

    // Pushes a refresh trigger to browsers currently open on a ticket detail page; internal changes stay in the staff room.
    Task NotifyTicketUpdatedAsync(
        int ticketId,
        bool staffOnly,
        CancellationToken cancellationToken = default);
}