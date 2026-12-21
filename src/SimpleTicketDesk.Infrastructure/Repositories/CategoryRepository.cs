using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Categories.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// EF Core implementation for categories; the ticket-usage check ignores the query filter so the foreign key stays safe.
public sealed class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _dbContext;

    public CategoryRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new CategoryDto
            {
                Id = category.Id,
                Name = category.Name,
                TeamId = category.TeamId,
                TeamName = category.Team != null ? category.Team.Name : null,
                IsActive = category.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await _dbContext.Categories.FirstOrDefaultAsync(category => category.Id == id, cancellationToken);
    }

    public async Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken cancellationToken)
    {
        var query = _dbContext.Categories.AsNoTracking();

        if (excludeId.HasValue)
        {
            query = query.Where(category => category.Id != excludeId.Value);
        }

        var pattern = EscapeLikePattern(name);
        return await query.AnyAsync(category => EF.Functions.ILike(category.Name, pattern, "\\"), cancellationToken);
    }

    public async Task<bool> IsUsedByAnyTicketAsync(int categoryId, CancellationToken cancellationToken)
    {
        // IgnoreQueryFilters is required: soft-deleted tickets still hold a foreign key, so a physical DELETE would fail.
        return await _dbContext.Tickets
            .IgnoreQueryFilters()
            .AnyAsync(ticket => ticket.CategoryId == categoryId, cancellationToken);
    }

    public Task AddAsync(Category category, CancellationToken cancellationToken)
    {
        _dbContext.Categories.Add(category);
        return Task.CompletedTask;
    }

    public void Remove(Category category)
    {
        _dbContext.Categories.Remove(category);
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
