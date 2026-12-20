using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Automation;

// Queries used only by the background automation scan; keeps SLA/auto-close SQL out of the interactive ticket repository.
public interface ITicketAutomationRepository
{
    Task<IReadOnlyList<Ticket>> GetOverdueForSlaAsync(DateTime now, CancellationToken cancellationToken);

    Task<IReadOnlyList<Ticket>> GetResolvedPastDeadlineAsync(DateTime cutoff, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
