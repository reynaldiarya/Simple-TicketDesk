using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SimpleTicketDesk.Application.Audit;
using SimpleTicketDesk.Application.Notifications;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Automation;

// One automation pass: flag SLA-breaching tickets and raise priority once, then auto-close stale Resolved tickets.
public sealed class TicketAutomationService : ITicketAutomationService
{
    private const double DefaultAutoCloseDays = 3;

    private readonly ITicketAutomationRepository _repository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ITicketNotificationService _notificationService;
    private readonly TicketAutomationOptions _options;
    private readonly ILogger<TicketAutomationService> _logger;

    public TicketAutomationService(
        ITicketAutomationRepository repository,
        IAuditLogRepository auditLogRepository,
        ITicketNotificationService notificationService,
        IOptions<TicketAutomationOptions> options,
        ILogger<TicketAutomationService> logger)
    {
        _repository = repository;
        _auditLogRepository = auditLogRepository;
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
            var previousPriority = ticket.Priority;
            ticket.IsSlaBreached = true;
            ticket.SlaBreachedAt = now;

            // Escalate one priority step per breach; Urgent is already the top tier.
            if (previousPriority < TicketPriority.Urgent)
            {
                ticket.Priority = (TicketPriority)((int)previousPriority + 1);

                // Automated escalation has no user actor; audit history records it as System in the same save below.
                _auditLogRepository.Add(new AuditLog
                {
                    TicketId = ticket.Id,
                    ActorUserId = null,
                    Action = AuditAction.PriorityChanged,
                    OldValue = previousPriority.ToString(),
                    NewValue = ticket.Priority.ToString(),
                    CreatedAt = now
                });
            }

            ticket.UpdatedAt = now;
            escalatedCount++;
        }

        var autoCloseDays = double.IsFinite(_options.ResolvedAutoCloseAfterDays) &&
                            _options.ResolvedAutoCloseAfterDays > 0
            ? _options.ResolvedAutoCloseAfterDays
            : DefaultAutoCloseDays;
        var cutoff = now.AddDays(-autoCloseDays);
        var staleResolvedTickets = await _repository.GetResolvedPastDeadlineAsync(cutoff, cancellationToken);
        foreach (var ticket in staleResolvedTickets)
        {
            ticket.Status = TicketStatus.Closed;
            ticket.UpdatedAt = now;

            // Auto-close is a Resolved -> Closed status change with no user actor; record it as System.
            _auditLogRepository.Add(new AuditLog
            {
                TicketId = ticket.Id,
                ActorUserId = null,
                Action = AuditAction.StatusChanged,
                OldValue = TicketStatusMachine.GetDisplayName(TicketStatus.Resolved),
                NewValue = TicketStatusMachine.GetDisplayName(TicketStatus.Closed),
                CreatedAt = now
            });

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