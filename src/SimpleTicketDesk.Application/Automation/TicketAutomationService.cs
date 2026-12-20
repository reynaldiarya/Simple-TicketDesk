using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SimpleTicketDesk.Application.Notifications;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Automation;

// One automation pass: flag SLA-breaching tickets and raise priority once, then auto-close stale Resolved tickets.
public sealed class TicketAutomationService : ITicketAutomationService
{
    private const double DefaultAutoCloseDays = 3;

    private readonly ITicketAutomationRepository _repository;
    private readonly ITicketNotificationService _notificationService;
    private readonly TicketAutomationOptions _options;
    private readonly ILogger<TicketAutomationService> _logger;

    public TicketAutomationService(
        ITicketAutomationRepository repository,
        ITicketNotificationService notificationService,
        IOptions<TicketAutomationOptions> options,
        ILogger<TicketAutomationService> logger)
    {
        _repository = repository;
        _notificationService = notificationService;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<TicketAutomationRunResult> RunOnceAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var escalatedCount = 0;
        var autoClosedCount = 0;
        var ticketsToAutoClose = new List<Ticket>();

        var overdueTickets = await _repository.GetOverdueForSlaAsync(now, cancellationToken);
        foreach (var ticket in overdueTickets)
        {
            ticket.IsSlaBreached = true;
            ticket.SlaBreachedAt = now;

            // Escalate one priority step per breach; Urgent is already the top tier.
            if (ticket.Priority < TicketPriority.Urgent)
            {
                ticket.Priority = (TicketPriority)((int)ticket.Priority + 1);
            }

            ticket.UpdatedAt = now;
            escalatedCount++;
        }

        var autoCloseDays = double.IsFinite(_options.ResolvedAutoCloseAfterDays) && _options.ResolvedAutoCloseAfterDays > 0
            ? _options.ResolvedAutoCloseAfterDays
            : DefaultAutoCloseDays;
        var cutoff = now.AddDays(-autoCloseDays);
        var staleResolvedTickets = await _repository.GetResolvedPastDeadlineAsync(cutoff, cancellationToken);
        foreach (var ticket in staleResolvedTickets)
        {
            ticket.Status = TicketStatus.Closed;
            ticket.UpdatedAt = now;
            ticketsToAutoClose.Add(ticket);
            autoClosedCount++;
        }

        if (escalatedCount > 0 || autoClosedCount > 0)
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }

        // Notify only after the database changes are committed so emails never describe a rolled-back transition.
        foreach (var ticket in ticketsToAutoClose)
        {
            try
            {
                await _notificationService.NotifyStatusChangedAsync(
                    ticket,
                    TicketStatus.Resolved,
                    TicketStatus.Closed,
                    actorUserId: null,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                // The auto-close itself succeeded; a notification failure must not undo it or kill the worker loop.
                _logger.LogError(ex, "Failed to queue auto-close notification for ticket {TicketId}.", ticket.Id);
            }
        }

        return new TicketAutomationRunResult(escalatedCount, autoClosedCount);
    }
}
