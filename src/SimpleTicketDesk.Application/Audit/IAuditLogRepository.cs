using SimpleTicketDesk.Application.Audit.Dtos;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Audit;

// Audit persistence contract: writes share the caller's unit of work so business change and audit row commit together.
public interface IAuditLogRepository
{
    void Add(AuditLog auditLog);

    Task<IReadOnlyList<AuditLogDto>> GetByTicketAsync(int ticketId, CancellationToken cancellationToken);

    Task<PagedResult<AuditLogDto>> GetPagedAsync(int page, int pageSize, CancellationToken cancellationToken);
}
