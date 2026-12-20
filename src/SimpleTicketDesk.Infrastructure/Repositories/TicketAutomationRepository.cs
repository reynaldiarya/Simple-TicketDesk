using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Automation;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// Tracked queries for the background scanner; the soft-delete query filter keeps deleted tickets out automatically.
public sealed class TicketAutomationRepository : ITicketAutomationRepository
{
    private readonly AppDbContext _dbContext;

    public TicketAutomationRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Ticket>> GetOverdueForSlaAsync(DateTime now, CancellationToken cancellationToken)
    {
        return await _dbContext.Tickets
            .Where(ticket =>
                !ticket.IsSlaBreached
                && (ticket.Status == TicketStatus.Open
                    || ticket.Status == TicketStatus.InProgress
                    || ticket.Status == TicketStatus.WaitingForCustomer)
                && ((ticket.FirstRespondedAt == null
                        && ticket.FirstResponseDueAt != null
                        && ticket.FirstResponseDueAt <= now)
                    || (ticket.ResolutionDueAt != null && ticket.ResolutionDueAt <= now)))
            .OrderBy(ticket => ticket.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Ticket>> GetResolvedPastDeadlineAsync(DateTime cutoff, CancellationToken cancellationToken)
    {
        return await _dbContext.Tickets
            .Where(ticket =>
                ticket.Status == TicketStatus.Resolved
                && ((ticket.ResolvedAt != null && ticket.ResolvedAt <= cutoff)
                    || (ticket.ResolvedAt == null && ticket.UpdatedAt <= cutoff)))
            .OrderBy(ticket => ticket.Id)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
