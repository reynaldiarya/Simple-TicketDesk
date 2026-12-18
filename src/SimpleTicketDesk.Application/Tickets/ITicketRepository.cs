using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Tickets;

// Kontrak data access tiket; dipisahkan agar service tidak mengetahui EF Core/PostgreSQL (mirip repository di Laravel).
public interface ITicketRepository
{
    Task<PagedResult<TicketListItemDto>> GetPagedAsync(TicketFilter filter, CancellationToken cancellationToken);

    Task<TicketDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken);

    Task<Ticket?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task AddAsync(Ticket ticket, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
