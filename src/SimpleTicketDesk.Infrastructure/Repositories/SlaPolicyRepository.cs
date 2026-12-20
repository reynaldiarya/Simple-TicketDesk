using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Sla;
using SimpleTicketDesk.Application.Sla.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// EF Core SLA policy repository: DTOs for listings, tracked entity for admin updates.
public sealed class SlaPolicyRepository : ISlaPolicyRepository
{
    private readonly AppDbContext _dbContext;

    public SlaPolicyRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<SlaPolicyDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.SlaPolicies
            .AsNoTracking()
            .OrderByDescending(policy => policy.Priority)
            .Select(policy => new SlaPolicyDto
            {
                Id = policy.Id,
                Priority = policy.Priority,
                FirstResponseHours = policy.FirstResponseHours,
                ResolutionHours = policy.ResolutionHours
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<SlaPolicy?> GetByPriorityAsync(TicketPriority priority, CancellationToken cancellationToken)
    {
        return await _dbContext.SlaPolicies
            .FirstOrDefaultAsync(policy => policy.Priority == priority, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
