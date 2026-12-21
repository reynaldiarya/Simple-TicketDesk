using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Audit;
using SimpleTicketDesk.Application.Audit.Dtos;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// EF Core audit log repository: inserts share the caller's DbContext transaction, reads project display-ready rows.
public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly AppDbContext _dbContext;

    public AuditLogRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(AuditLog auditLog)
    {
        // No SaveChanges here: the ticket mutation and its audit rows must commit in one database transaction.
        _dbContext.AuditLogs.Add(auditLog);
    }

    public async Task<IReadOnlyList<AuditLogDto>> GetByTicketAsync(int ticketId, CancellationToken cancellationToken)
    {
        var query = _dbContext.AuditLogs
            .AsNoTracking()
            .Where(log => log.TicketId == ticketId)
            .OrderBy(log => log.CreatedAt)
            .ThenBy(log => log.Id);

        return await Project(query).ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<AuditLogDto>> GetPagedAsync(int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.AuditLogs.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);

        var totalPages = pageSize > 0 ? (int)Math.Ceiling(totalCount / (double)pageSize) : 0;
        var safePage = totalPages == 0 ? 1 : Math.Min(Math.Max(1, page), totalPages);

        var items = await Project(query
                .OrderByDescending(log => log.CreatedAt)
                .ThenByDescending(log => log.Id)
                .Skip((safePage - 1) * pageSize)
                .Take(pageSize))
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogDto>
        {
            Items = items,
            Page = safePage,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    private IQueryable<AuditLogDto> Project(IQueryable<AuditLog> query)
    {
        return query.Select(log => new AuditLogDto
        {
            Id = log.Id,
            TicketId = log.TicketId,
            TicketNumber = log.Ticket!.TicketNumber,
            // A missing actor id represents an automated/system change; otherwise resolve the current display name.
            ActorName = log.ActorUserId == null
                ? "System"
                : _dbContext.Users
                    .Where(user => user.Id == log.ActorUserId)
                    .Select(user => user.FullName)
                    .FirstOrDefault() ?? "Unknown",
            Action = log.Action,
            OldValue = log.OldValue,
            NewValue = log.NewValue,
            CreatedAt = log.CreatedAt
        });
    }
}