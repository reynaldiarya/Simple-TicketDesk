using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Teams;
using SimpleTicketDesk.Application.Teams.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// EF Core implementation for teams; the in-use guard also checks soft-deleted tickets and Identity users holding the team.
public sealed class TeamRepository : ITeamRepository
{
    private readonly AppDbContext _dbContext;

    public TeamRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TeamDto>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        var query = _dbContext.Teams.AsNoTracking();

        if (!includeInactive)
        {
            query = query.Where(team => team.IsActive);
        }

        return await query
            .OrderBy(team => team.Name)
            .Select(team => new TeamDto
            {
                Id = team.Id,
                Name = team.Name,
                Description = team.Description,
                IsActive = team.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Team?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await _dbContext.Teams.FirstOrDefaultAsync(team => team.Id == id, cancellationToken);
    }

    public async Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken cancellationToken)
    {
        var query = _dbContext.Teams.AsNoTracking();

        if (excludeId.HasValue)
        {
            query = query.Where(team => team.Id != excludeId.Value);
        }

        var pattern = EscapeLikePattern(name);
        return await query.AnyAsync(team => EF.Functions.ILike(team.Name, pattern, "\\"), cancellationToken);
    }

    public async Task<bool> IsInUseAsync(int teamId, CancellationToken cancellationToken)
    {
        if (await _dbContext.Categories.AsNoTracking()
                .AnyAsync(category => category.TeamId == teamId, cancellationToken))
        {
            return true;
        }

        if (await _dbContext.Users.AsNoTracking().AnyAsync(user => user.TeamId == teamId, cancellationToken))
        {
            return true;
        }

        // IgnoreQueryFilters is required: soft-deleted tickets still hold the foreign key.
        return await _dbContext.Tickets.IgnoreQueryFilters()
            .AnyAsync(ticket => ticket.TeamId == teamId, cancellationToken);
    }

    public Task AddAsync(Team team, CancellationToken cancellationToken)
    {
        _dbContext.Teams.Add(team);
        return Task.CompletedTask;
    }

    public void Remove(Team team)
    {
        _dbContext.Teams.Remove(team);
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