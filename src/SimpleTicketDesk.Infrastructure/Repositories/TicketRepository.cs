using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// EF Core implementation for tickets: role-based visibility, SQL-side filtering/pagination, projection to DTOs, and AsNoTracking for read pages.
public sealed class TicketRepository : ITicketRepository
{
    private readonly AppDbContext _dbContext;

    public TicketRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<TicketListItemDto>> GetPagedAsync(
        TicketFilter filter,
        TicketVisibility visibility,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Tickets.AsNoTracking().ApplyVisibility(visibility);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{EscapeLikePattern(filter.Search.Trim())}%";

            // ILike is the PostgreSQL case-insensitive search operator; this is still a substring scan, not an index seek.
            query = query.Where(ticket =>
                EF.Functions.ILike(ticket.Title, pattern, "\\") ||
                EF.Functions.ILike(ticket.TicketNumber, pattern, "\\"));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // If the URL requests a page beyond the range, clamp it to the last page so the UI does not show an odd empty page.
        var totalPages = filter.PageSize > 0
            ? (int)Math.Ceiling(totalCount / (double)filter.PageSize)
            : 0;
        var page = totalPages == 0
            ? 1
            : Math.Min(filter.Page, totalPages);

        var items = await query
            .OrderByDescending(ticket => ticket.CreatedAt)
            .ThenByDescending(ticket => ticket.Id)
            .Skip((page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(ticket => new TicketListItemDto
            {
                Id = ticket.Id,
                TicketNumber = ticket.TicketNumber,
                Title = ticket.Title,
                CategoryName = ticket.Category!.Name,
                AssignedAgentName = ticket.AssignedAgentId == null
                    ? null
                    : _dbContext.Users
                        .Where(user => user.Id == ticket.AssignedAgentId)
                        .Select(user => user.FullName)
                        .FirstOrDefault(),
                Priority = ticket.Priority,
                Status = ticket.Status,
                CreatedAt = ticket.CreatedAt,
                UpdatedAt = ticket.UpdatedAt,
                IsSlaBreached = ticket.IsSlaBreached
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<TicketListItemDto>
        {
            Items = items,
            Page = page,
            PageSize = filter.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<TicketDetailsDto?> GetDetailsAsync(
        int id,
        TicketVisibility visibility,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Tickets.AsNoTracking()
            .ApplyVisibility(visibility)
            .Where(ticket => ticket.Id == id)
            .Select(ticket => new TicketDetailsDto
            {
                Id = ticket.Id,
                TicketNumber = ticket.TicketNumber,
                Title = ticket.Title,
                Description = ticket.Description,
                CategoryId = ticket.CategoryId,
                CategoryName = ticket.Category!.Name,
                CreatedByUserId = ticket.CreatedByUserId,
                TeamId = ticket.TeamId,
                TeamName = ticket.Team != null ? ticket.Team.Name : null,
                CreatedByName = _dbContext.Users
                    .Where(user => user.Id == ticket.CreatedByUserId)
                    .Select(user => user.FullName)
                    .FirstOrDefault() ?? "Unknown",
                AssignedAgentId = ticket.AssignedAgentId,
                AssignedAgentName = ticket.AssignedAgentId == null
                    ? null
                    : _dbContext.Users
                        .Where(user => user.Id == ticket.AssignedAgentId)
                        .Select(user => user.FullName)
                        .FirstOrDefault(),
                Priority = ticket.Priority,
                Status = ticket.Status,
                CreatedAt = ticket.CreatedAt,
                UpdatedAt = ticket.UpdatedAt,
                FirstResponseDueAt = ticket.FirstResponseDueAt,
                ResolutionDueAt = ticket.ResolutionDueAt,
                FirstRespondedAt = ticket.FirstRespondedAt,
                ResolvedAt = ticket.ResolvedAt,
                IsSlaBreached = ticket.IsSlaBreached,
                SlaBreachedAt = ticket.SlaBreachedAt
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Ticket?> GetByIdAsync(
        int id,
        TicketVisibility visibility,
        CancellationToken cancellationToken)
    {
        // Intentionally tracked because the service will modify this entity (edit/status/assignment/soft delete) and save it.
        return await _dbContext.Tickets
            .ApplyVisibility(visibility)
            .FirstOrDefaultAsync(ticket => ticket.Id == id, cancellationToken);
    }

    public Task AddAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        _dbContext.Tickets.Add(ticket);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string EscapeLikePattern(string value)
    {
        return value
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
    }
}
