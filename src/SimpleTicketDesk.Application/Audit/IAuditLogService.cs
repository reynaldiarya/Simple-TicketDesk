using SimpleTicketDesk.Application.Audit.Dtos;
using SimpleTicketDesk.Application.Common;

namespace SimpleTicketDesk.Application.Audit;

// Admin-facing read contract for the global audit log page.
public interface IAuditLogService
{
    Task<PagedResult<AuditLogDto>> GetPagedAsync(int page = 1, int pageSize = 20,
        CancellationToken cancellationToken = default);
}