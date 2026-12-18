using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Tickets;

// Ticket data-access contract; kept separate so the service has no knowledge of EF Core/PostgreSQL (similar to a Laravel repository).
public interface ITicketRepository
{
    Task<PagedResult<TicketListItemDto>> GetPagedAsync(TicketFilter filter, CancellationToken cancellationToken);

    Task<TicketDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken);

    Task<Ticket?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task AddAsync(Ticket ticket, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
