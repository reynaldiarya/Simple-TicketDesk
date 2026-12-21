using Microsoft.AspNetCore.SignalR;
using SimpleTicketDesk.Application.Notifications;
using SimpleTicketDesk.Web.Hubs;

namespace SimpleTicketDesk.Web.Services;

// Bridges Application realtime notifications to SignalR groups; failures are handled by the caller after the database commit.
public sealed class SignalRTicketRealtimeNotifier : ITicketRealtimeNotifier
{
    private const string ClientEventName = "TicketNotification";
    private const string TicketUpdatedEventName = "TicketUpdated";

    private readonly IHubContext<TicketHub> _hubContext;

    public SignalRTicketRealtimeNotifier(IHubContext<TicketHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyStaffAsync(
        TicketRealtimeNotification notification,
        int? teamId = null,
        CancellationToken cancellationToken = default)
    {
        // Team tickets notify admins and the owning team; general tickets notify admins and teamless agents.
        var groups = teamId.HasValue
            ? new[] { TicketHub.AdminsGroup, TicketHub.TeamGroup(teamId.Value) }
            : new[] { TicketHub.AdminsGroup, TicketHub.GeneralStaffGroup };

        return _hubContext.Clients.Groups(groups).SendAsync(ClientEventName, notification, cancellationToken);
    }

    public Task NotifyUsersAsync(
        IEnumerable<string> userIds,
        TicketRealtimeNotification notification,
        CancellationToken cancellationToken = default)
    {
        var groups = userIds
            .Where(userId => !string.IsNullOrWhiteSpace(userId))
            .Distinct(StringComparer.Ordinal)
            .Select(TicketHub.UserGroup)
            .ToList();

        if (groups.Count == 0)
        {
            return Task.CompletedTask;
        }

        return _hubContext.Clients.Groups(groups).SendAsync(ClientEventName, notification, cancellationToken);
    }

    public Task NotifyTicketUpdatedAsync(
        int ticketId,
        bool staffOnly,
        CancellationToken cancellationToken = default)
    {
        var group = staffOnly
            ? TicketHub.TicketStaffGroup(ticketId)
            : TicketHub.TicketPublicGroup(ticketId);

        return _hubContext.Clients.Group(group).SendAsync(
            TicketUpdatedEventName,
            new { ticketId },
            cancellationToken);
    }
}