using SimpleTicketDesk.Application.Audit.Dtos;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;

namespace SimpleTicketDesk.Application.Audit;

// Normalizes paging and fails closed for non-admin callers so audit history stays an admin report.
public sealed class AuditLogService : IAuditLogService
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ICurrentUser _currentUser;

    public AuditLogService(IAuditLogRepository auditLogRepository, ICurrentUser currentUser)
    {
        _auditLogRepository = auditLogRepository;
        _currentUser = currentUser;
    }

    public Task<PagedResult<AuditLogDto>> GetPagedAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || !_currentUser.IsInRole(AppRoles.Admin))
        {
            return Task.FromResult(new PagedResult<AuditLogDto>
            {
                Page = 1,
                PageSize = DefaultPageSize,
                TotalCount = 0
            });
        }

        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize is < 1 or > MaxPageSize ? DefaultPageSize : pageSize;
        return _auditLogRepository.GetPagedAsync(normalizedPage, normalizedPageSize, cancellationToken);
    }
}
