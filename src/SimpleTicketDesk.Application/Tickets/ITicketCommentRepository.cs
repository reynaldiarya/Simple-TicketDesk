using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Tickets;

// Data access for ticket conversation entries; internal notes are filtered in SQL when includeInternal is false.
public interface ITicketCommentRepository
{
    Task<IReadOnlyList<TicketCommentDto>> GetByTicketAsync(int ticketId, bool includeInternal,
        CancellationToken cancellationToken);

    Task AddAsync(TicketComment comment, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}