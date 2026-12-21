using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.CannedResponses;
using SimpleTicketDesk.Application.CannedResponses.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// EF Core implementation for canned responses; case-insensitive uniqueness check mirrors category validation.
public sealed class CannedResponseRepository : ICannedResponseRepository
{
    private readonly AppDbContext _dbContext;

    public CannedResponseRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CannedResponseDto>> GetAllAsync(bool includeInactive,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.CannedResponses.AsNoTracking();

        if (!includeInactive)
        {
            query = query.Where(response => response.IsActive);
        }

        return await query
            .OrderBy(response => response.Title)
            .Select(response => new CannedResponseDto
            {
                Id = response.Id,
                Title = response.Title,
                Body = response.Body,
                IsActive = response.IsActive,
                CreatedAt = response.CreatedAt,
                UpdatedAt = response.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<CannedResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await _dbContext.CannedResponses.FirstOrDefaultAsync(response => response.Id == id, cancellationToken);
    }

    public async Task<bool> TitleExistsAsync(string title, int? excludeId, CancellationToken cancellationToken)
    {
        var query = _dbContext.CannedResponses.AsNoTracking();

        if (excludeId.HasValue)
        {
            query = query.Where(response => response.Id != excludeId.Value);
        }

        var pattern = EscapeLikePattern(title);
        return await query.AnyAsync(response => EF.Functions.ILike(response.Title, pattern, "\\"), cancellationToken);
    }

    public Task AddAsync(CannedResponse response, CancellationToken cancellationToken)
    {
        _dbContext.CannedResponses.Add(response);
        return Task.CompletedTask;
    }

    public void Remove(CannedResponse response)
    {
        _dbContext.CannedResponses.Remove(response);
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