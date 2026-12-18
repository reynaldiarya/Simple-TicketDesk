using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// Implementasi EF Core untuk tiket: filter/pagination di SQL, projection ke DTO, dan AsNoTracking untuk halaman baca.
public sealed class TicketRepository : ITicketRepository
{
    private readonly AppDbContext _dbContext;

    public TicketRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<TicketListItemDto>> GetPagedAsync(
        TicketFilter filter,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Tickets.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{EscapeLikePattern(filter.Search.Trim())}%";

            // ILike adalah operator PostgreSQL untuk pencarian case-insensitive; masih substring scan, bukan seek index.
            query = query.Where(ticket =>
                EF.Functions.ILike(ticket.Title, pattern, "\\") ||
                EF.Functions.ILike(ticket.TicketNumber, pattern, "\\"));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // Jika URL meminta halaman di luar jangkauan, koreksi ke halaman terakhir agar UI tidak menampilkan halaman kosong aneh.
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
                Priority = ticket.Priority,
                Status = ticket.Status,
                CreatedAt = ticket.CreatedAt,
                UpdatedAt = ticket.UpdatedAt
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

    public async Task<TicketDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken)
    {
        return await _dbContext.Tickets
            .AsNoTracking()
            .Where(ticket => ticket.Id == id)
            .Select(ticket => new TicketDetailsDto
            {
                Id = ticket.Id,
                TicketNumber = ticket.TicketNumber,
                Title = ticket.Title,
                Description = ticket.Description,
                CategoryId = ticket.CategoryId,
                CategoryName = ticket.Category!.Name,
                Priority = ticket.Priority,
                Status = ticket.Status,
                CreatedAt = ticket.CreatedAt,
                UpdatedAt = ticket.UpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Ticket?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        // Sengaja tracking karena entity ini akan diubah (edit/soft delete) lalu disimpan service.
        return await _dbContext.Tickets.FirstOrDefaultAsync(ticket => ticket.Id == id, cancellationToken);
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
