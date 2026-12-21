using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SimpleTicketDesk.Application.Audit;
using SimpleTicketDesk.Application.Audit.Dtos;
using SimpleTicketDesk.Application.Automation;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Notifications;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Tests.Unit;

// Verifies SLA breach escalation, System audit attribution, and auto-close without touching a database.
public sealed class TicketAutomationServiceTests
{
    [Fact]
    public async Task RunOnceAsync_FlagsBreachesEscalatesOnceAndAutoClosesResolvedTickets()
    {
        var overdueLow = new Ticket { Id = 1, Priority = TicketPriority.Low, Status = TicketStatus.Open };
        var overdueUrgent = new Ticket { Id = 2, Priority = TicketPriority.Urgent, Status = TicketStatus.InProgress };
        var staleResolved = new Ticket { Id = 3, Priority = TicketPriority.High, Status = TicketStatus.Resolved };

        var repository = new AutomationRepositoryStub
        {
            OverdueTickets = [overdueLow, overdueUrgent],
            StaleResolvedTickets = [staleResolved]
        };
        var auditLogs = new RecordingAuditLogRepository();
        var notifications = new RecordingNotificationService();
        var service = CreateService(repository, auditLogs, notifications, autoCloseDays: 3);

        var before = DateTime.UtcNow;
        var result = await service.RunOnceAsync();
        var after = DateTime.UtcNow;

        Assert.Equal(2, result.EscalatedCount);
        Assert.Equal(1, result.AutoClosedCount);
        Assert.Equal(1, repository.SaveChangesCalls);

        Assert.True(overdueLow.IsSlaBreached);
        Assert.Equal(TicketPriority.Medium, overdueLow.Priority);
        Assert.NotNull(overdueLow.SlaBreachedAt);
        Assert.InRange(overdueLow.SlaBreachedAt!.Value, before, after);

        Assert.True(overdueUrgent.IsSlaBreached);
        Assert.Equal(TicketPriority.Urgent, overdueUrgent.Priority);
        Assert.NotNull(overdueUrgent.SlaBreachedAt);

        Assert.Equal(TicketStatus.Closed, staleResolved.Status);
        Assert.InRange(staleResolved.UpdatedAt, before, after);
        Assert.NotNull(repository.CapturedAutoCloseCutoff);
        Assert.InRange(repository.CapturedAutoCloseCutoff!.Value, before.AddDays(-3), after.AddDays(-3));

        Assert.Collection(
            auditLogs.Added.OrderBy(log => log.TicketId),
            lowLog =>
            {
                Assert.Equal(overdueLow.Id, lowLog.TicketId);
                Assert.Null(lowLog.ActorUserId);
                Assert.Equal(AuditAction.PriorityChanged, lowLog.Action);
                Assert.Equal(nameof(TicketPriority.Low), lowLog.OldValue);
                Assert.Equal(nameof(TicketPriority.Medium), lowLog.NewValue);
            },
            closeLog =>
            {
                Assert.Equal(staleResolved.Id, closeLog.TicketId);
                Assert.Null(closeLog.ActorUserId);
                Assert.Equal(AuditAction.StatusChanged, closeLog.Action);
                Assert.Equal("Resolved", closeLog.OldValue);
                Assert.Equal("Closed", closeLog.NewValue);
            });

        var notification = Assert.Single(notifications.StatusChanges);
        Assert.Equal(staleResolved.Id, notification.TicketId);
        Assert.Equal(TicketStatus.Resolved, notification.OldStatus);
        Assert.Equal(TicketStatus.Closed, notification.NewStatus);
        Assert.Null(notification.ActorUserId);
    }

    [Fact]
    public async Task RunOnceAsync_SkipsSaveAndNotificationsWhenNothingChanges()
    {
        var repository = new AutomationRepositoryStub();
        var auditLogs = new RecordingAuditLogRepository();
        var notifications = new RecordingNotificationService();
        var service = CreateService(repository, auditLogs, notifications, autoCloseDays: 3);

        var result = await service.RunOnceAsync();

        Assert.Equal(0, result.EscalatedCount);
        Assert.Equal(0, result.AutoClosedCount);
        Assert.Equal(0, repository.SaveChangesCalls);
        Assert.Empty(auditLogs.Added);
        Assert.Empty(notifications.StatusChanges);
    }

    [Fact]
    public async Task RunOnceAsync_ContinuesAfterANotificationFailure()
    {
        var first = new Ticket { Id = 10, Priority = TicketPriority.Low, Status = TicketStatus.Resolved };
        var second = new Ticket { Id = 11, Priority = TicketPriority.Low, Status = TicketStatus.Resolved };
        var repository = new AutomationRepositoryStub { StaleResolvedTickets = [first, second] };
        var notifications = new RecordingNotificationService { FailForTicketId = first.Id };
        var service = CreateService(repository, new RecordingAuditLogRepository(), notifications, autoCloseDays: 3);

        var result = await service.RunOnceAsync();

        Assert.Equal(2, result.AutoClosedCount);
        Assert.Equal(TicketStatus.Closed, first.Status);
        Assert.Equal(TicketStatus.Closed, second.Status);
        Assert.Equal([first.Id, second.Id], notifications.StatusChanges.Select(item => item.TicketId));
    }

    private static TicketAutomationService CreateService(
        AutomationRepositoryStub repository,
        RecordingAuditLogRepository auditLogs,
        RecordingNotificationService notifications,
        double autoCloseDays)
    {
        return new TicketAutomationService(
            repository,
            auditLogs,
            notifications,
            Options.Create(new TicketAutomationOptions { ResolvedAutoCloseAfterDays = autoCloseDays }),
            NullLogger<TicketAutomationService>.Instance);
    }

    private sealed class AutomationRepositoryStub : ITicketAutomationRepository
    {
        public IReadOnlyList<Ticket> OverdueTickets { get; init; } = [];

        public IReadOnlyList<Ticket> StaleResolvedTickets { get; init; } = [];

        public int SaveChangesCalls { get; private set; }

        public DateTime? CapturedAutoCloseCutoff { get; private set; }

        public Task<IReadOnlyList<Ticket>> GetOverdueForSlaAsync(DateTime now, CancellationToken cancellationToken)
        {
            return Task.FromResult(OverdueTickets);
        }

        public Task<IReadOnlyList<Ticket>> GetResolvedPastDeadlineAsync(DateTime cutoff,
            CancellationToken cancellationToken)
        {
            CapturedAutoCloseCutoff = cutoff;
            return Task.FromResult(StaleResolvedTickets);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCalls++;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingAuditLogRepository : IAuditLogRepository
    {
        public List<AuditLog> Added { get; } = [];

        public void Add(AuditLog auditLog)
        {
            Added.Add(auditLog);
        }

        public Task<IReadOnlyList<AuditLogDto>> GetByTicketAsync(int ticketId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<PagedResult<AuditLogDto>> GetPagedAsync(int page, int pageSize, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class RecordingNotificationService : ITicketNotificationService
    {
        public List<(int TicketId, TicketStatus OldStatus, TicketStatus NewStatus, string? ActorUserId)> StatusChanges
        {
            get;
        } = [];

        public int? FailForTicketId { get; init; }

        public Task NotifyTicketCreatedAsync(Ticket ticket, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task NotifyCommentAddedAsync(
            Ticket ticket,
            TicketComment comment,
            bool authorIsStaff,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task NotifyStatusChangedAsync(
            Ticket ticket,
            TicketStatus oldStatus,
            TicketStatus newStatus,
            string? actorUserId,
            CancellationToken cancellationToken = default)
        {
            StatusChanges.Add((ticket.Id, oldStatus, newStatus, actorUserId));
            if (FailForTicketId == ticket.Id)
            {
                throw new InvalidOperationException("Simulated notification queue failure.");
            }

            return Task.CompletedTask;
        }
    }
}