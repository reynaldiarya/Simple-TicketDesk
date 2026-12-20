using SimpleTicketDesk.Application.Sla.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Sla;

// SLA policy data-access contract; GetAllAsync returns DTOs while GetByPriorityAsync returns a tracked entity for updates.
public interface ISlaPolicyRepository
{
    Task<IReadOnlyList<SlaPolicyDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<SlaPolicy?> GetByPriorityAsync(TicketPriority priority, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
