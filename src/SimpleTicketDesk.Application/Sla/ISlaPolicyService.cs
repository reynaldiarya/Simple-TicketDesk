using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Sla.Dtos;

namespace SimpleTicketDesk.Application.Sla;

// Admin-facing contract for viewing and changing SLA targets per ticket priority.
public interface ISlaPolicyService
{
    Task<IReadOnlyList<SlaPolicyDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(UpdateSlaPolicyRequest request, CancellationToken cancellationToken = default);
}
