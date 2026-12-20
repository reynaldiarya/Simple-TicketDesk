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
                && (
                    // Active tickets currently past a pending deadline.
                    ((ticket.Status == TicketStatus.Open
                            || ticket.Status == TicketStatus.InProgress
                            || ticket.Status == TicketStatus.WaitingForCustomer)
                        && ((ticket.FirstRespondedAt == null
                                && ticket.FirstResponseDueAt != null
                                && ticket.FirstResponseDueAt <= now)
                            || (ticket.ResolutionDueAt != null && ticket.ResolutionDueAt <= now)))
                    // Late first responses or resolutions made between scanner ticks must still be caught and flagged once.
                    || (ticket.FirstRespondedAt != null
                        && ticket.FirstResponseDueAt != null
                        && ticket.FirstRespondedAt > ticket.FirstResponseDueAt)
                    || (ticket.ResolvedAt != null
                        && ticket.ResolutionDueAt != null
                        && ticket.ResolvedAt > ticket.ResolutionDueAt)))
            .OrderBy(ticket => ticket.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Ticket>> GetResolvedPastDeadlineAsync(DateTime cutoff, CancellationToken cancellationToken)
    {
        return await _dbContext.Tickets
            .Where(ticket =>
                ticket.Status == TicketStatus.Resolved
                && ((ticket.ResolvedAt != null && ticket.ResolvedAt <= cutoff)
                    || (ticket.ResolvedAt == null && ticket.UpdatedAt <= cutoff))
                // Only auto-close when the customer has not responded; a public customer reply restarts the silence window.
                && !ticket.Comments.Any(comment =>
                    !comment.IsInternal
                    && comment.AuthorUserId == ticket.CreatedByUserId
                    && comment.CreatedAt > cutoff))
            .OrderBy(ticket => ticket.Id)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
