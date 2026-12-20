using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Notifications;

// Builds and queues customer/staff notifications for new tickets, public replies, and status changes.
public interface ITicketNotificationService
{
    Task NotifyTicketCreatedAsync(Ticket ticket, CancellationToken cancellationToken = default);

    Task NotifyCommentAddedAsync(
        Ticket ticket,
        TicketComment comment,
        bool authorIsStaff,
        CancellationToken cancellationToken = default);

    Task NotifyStatusChangedAsync(
        Ticket ticket,
        TicketStatus oldStatus,
        TicketStatus newStatus,
        string? actorUserId,
        CancellationToken cancellationToken = default);
}
