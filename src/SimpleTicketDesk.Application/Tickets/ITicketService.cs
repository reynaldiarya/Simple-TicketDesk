using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets.Dtos;

namespace SimpleTicketDesk.Application.Tickets;

// Kontrak aturan bisnis tiket yang dipanggil controller; semua validasi penting ada di implementasi service ini.
public interface ITicketService
{
    Task<PagedResult<TicketListItemDto>> GetPagedAsync(TicketFilter filter, CancellationToken cancellationToken = default);

    Task<TicketDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(CreateTicketRequest request, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(UpdateTicketRequest request, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
