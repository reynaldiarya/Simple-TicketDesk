using System.Text;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Users;
using SimpleTicketDesk.Application.Users.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Notifications;

// Composes notification emails from ticket data and enqueues them; internal notes are filtered out here as a second safeguard.
public sealed class TicketNotificationService : ITicketNotificationService
{
    private readonly IEmailQueue _emailQueue;
    private readonly IUserAdminService _userAdminService;

    public TicketNotificationService(IEmailQueue emailQueue, IUserAdminService userAdminService)
    {
        _emailQueue = emailQueue;
        _userAdminService = userAdminService;
    }

    public async Task NotifyTicketCreatedAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        var recipients = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Acknowledge receipt to the customer who opened the ticket.
        var creator = await GetUserAsync(ticket.CreatedByUserId, cancellationToken);
        if (creator is not null)
        {
            await QueueAsync(
                creator,
                $"[{ticket.TicketNumber}] We received your ticket: {ticket.Title}",
                BuildBody(
                    creator,
                    $"Your ticket {ticket.TicketNumber} has been created and our support team will review it shortly.",
                    ticket),
                recipients,
                cancellationToken);
        }

        // Alert the support team: Agents first, falling back to Admins when no Agent account exists yet.
        var staffRecipients = await GetStaffRecipientsAsync(cancellationToken);
        foreach (var staff in staffRecipients)
        {
            await QueueAsync(
                staff,
                $"[{ticket.TicketNumber}] New ticket: {ticket.Title}",
                BuildBody(
                    staff,
                    $"A new ticket was submitted by {creator?.FullName ?? "a customer"}.",
                    ticket),
                recipients,
                cancellationToken);
        }
    }

    public async Task NotifyCommentAddedAsync(
        Ticket ticket,
        TicketComment comment,
        bool authorIsStaff,
        CancellationToken cancellationToken = default)
    {
        // Internal notes must never be emailed, especially never to the customer.
        if (comment.IsInternal)
        {
            return;
        }

        var recipients = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (authorIsStaff)
        {
            var creator = await GetUserAsync(ticket.CreatedByUserId, cancellationToken);
            if (creator is not null && !string.Equals(creator.Id, comment.AuthorUserId, StringComparison.Ordinal))
            {
                await QueueAsync(
                    creator,
                    $"[{ticket.TicketNumber}] New reply on your ticket: {ticket.Title}",
                    BuildBody(creator, $"Support replied to your ticket:\n\n{comment.Body}", ticket),
                    recipients,
                    cancellationToken);
            }

            return;
        }

        // Customer reply: notify the responsible agent, or the queue when the ticket is still unassigned.
        var staffRecipients = await GetReplyStaffRecipientsAsync(ticket, cancellationToken);
        foreach (var staff in staffRecipients)
        {
            if (string.Equals(staff.Id, comment.AuthorUserId, StringComparison.Ordinal))
            {
                continue;
            }

            await QueueAsync(
                staff,
                $"[{ticket.TicketNumber}] Customer replied: {ticket.Title}",
                BuildBody(staff, $"The customer replied to this ticket:\n\n{comment.Body}", ticket),
                recipients,
                cancellationToken);
        }
    }

    public async Task NotifyStatusChangedAsync(
        Ticket ticket,
        TicketStatus oldStatus,
        TicketStatus newStatus,
        string? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var recipients = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var oldLabel = TicketStatusMachine.GetDisplayName(oldStatus);
        var newLabel = TicketStatusMachine.GetDisplayName(newStatus);
        var isAutomaticClose = actorUserId is null
                               && oldStatus == TicketStatus.Resolved
                               && newStatus == TicketStatus.Closed;

        // Notify the customer unless they performed the transition themselves.
        if (!string.Equals(ticket.CreatedByUserId, actorUserId, StringComparison.Ordinal))
        {
            var creator = await GetUserAsync(ticket.CreatedByUserId, cancellationToken);
            if (creator is not null)
            {
                var message = isAutomaticClose
                    ? "This ticket was closed automatically because no response was received after it was resolved. Create a new ticket if you need further help."
                    : $"The status of ticket {ticket.TicketNumber} changed from {oldLabel} to {newLabel}.";
                await QueueAsync(
                    creator,
                    $"[{ticket.TicketNumber}] Status changed to {newLabel}: {ticket.Title}",
                    BuildBody(creator, message, ticket),
                    recipients,
                    cancellationToken);
            }
        }

        // Notify the responsible agent when someone else (customer, admin, or system) changed the status.
        if (!string.IsNullOrEmpty(ticket.AssignedAgentId)
            && !string.Equals(ticket.AssignedAgentId, actorUserId, StringComparison.Ordinal))
        {
            var agent = await GetUserAsync(ticket.AssignedAgentId, cancellationToken);
            if (agent is not null)
            {
                var message = isAutomaticClose
                    ? $"Ticket {ticket.TicketNumber} was closed automatically because no response was received from the customer after it was resolved."
                    : $"The status of ticket {ticket.TicketNumber} changed from {oldLabel} to {newLabel}.";
                await QueueAsync(
                    agent,
                    $"[{ticket.TicketNumber}] Status changed to {newLabel}: {ticket.Title}",
                    BuildBody(agent, message, ticket),
                    recipients,
                    cancellationToken);
            }
        }
    }

    private async Task<UserDto?> GetUserAsync(string? userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        var user = await _userAdminService.GetByIdAsync(userId, cancellationToken);
        return user is not null && !string.IsNullOrWhiteSpace(user.Email) ? user : null;
    }

    private async Task<IReadOnlyList<UserDto>> GetStaffRecipientsAsync(CancellationToken cancellationToken)
    {
        var agents = await _userAdminService.GetAgentsAsync(cancellationToken);
        if (agents.Count > 0)
        {
            return agents;
        }

        var allUsers = await _userAdminService.GetAllAsync(cancellationToken);
        return allUsers.Where(user => user.Role == AppRoles.Admin).ToList();
    }

    private async Task<IReadOnlyList<UserDto>> GetReplyStaffRecipientsAsync(Ticket ticket,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(ticket.AssignedAgentId))
        {
            var assigned = await GetUserAsync(ticket.AssignedAgentId, cancellationToken);
            if (assigned is not null)
            {
                return [assigned];
            }
        }

        return await GetStaffRecipientsAsync(cancellationToken);
    }

    private async Task QueueAsync(
        UserDto recipient,
        string subject,
        string body,
        HashSet<string> alreadyQueued,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(recipient.Email) || !alreadyQueued.Add(recipient.Email))
        {
            return;
        }

        await _emailQueue.EnqueueAsync(
            new EmailMessage(recipient.Email, recipient.FullName, subject, body),
            cancellationToken);
    }

    private static string BuildBody(UserDto recipient, string message, Ticket ticket)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Hello {recipient.FullName},");
        builder.AppendLine();
        builder.AppendLine(message);
        builder.AppendLine();
        builder.AppendLine($"Ticket: {ticket.TicketNumber}");
        builder.AppendLine($"Title: {ticket.Title}");
        builder.AppendLine($"Priority: {DescribePriority(ticket.Priority)}");
        builder.AppendLine($"Status: {TicketStatusMachine.GetDisplayName(ticket.Status)}");
        builder.AppendLine();
        builder.AppendLine("This is an automated message from Simple TicketDesk.");
        return builder.ToString();
    }

    private static string DescribePriority(TicketPriority priority) => priority switch
    {
        TicketPriority.Low => "Low",
        TicketPriority.Medium => "Medium",
        TicketPriority.High => "High",
        TicketPriority.Urgent => "Urgent",
        _ => priority.ToString()
    };
}