using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Surveys;
using SimpleTicketDesk.Application.Surveys.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Infrastructure.Persistence;

namespace SimpleTicketDesk.Infrastructure.Repositories;

// EF Core implementation for satisfaction surveys; reads project the customer name without loading Identity entities.
public sealed class SatisfactionSurveyRepository : ISatisfactionSurveyRepository
{
    private readonly AppDbContext _dbContext;

    public SatisfactionSurveyRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<SatisfactionSurveyDto?> GetByTicketAsync(int ticketId, CancellationToken cancellationToken)
    {
        return await _dbContext.SatisfactionSurveys
            .AsNoTracking()
            .Where(survey => survey.TicketId == ticketId)
            .Select(survey => new SatisfactionSurveyDto
            {
                Id = survey.Id,
                TicketId = survey.TicketId,
                Rating = survey.Rating,
                Comment = survey.Comment,
                CustomerName = _dbContext.Users
                    .Where(user => user.Id == survey.CustomerUserId)
                    .Select(user => user.FullName)
                    .FirstOrDefault() ?? "Customer",
                SubmittedAt = survey.SubmittedAt
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> ExistsForTicketAsync(int ticketId, CancellationToken cancellationToken)
    {
        return _dbContext.SatisfactionSurveys
            .AsNoTracking()
            .AnyAsync(survey => survey.TicketId == ticketId, cancellationToken);
    }

    public Task AddAsync(SatisfactionSurvey survey, CancellationToken cancellationToken)
    {
        _dbContext.SatisfactionSurveys.Add(survey);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
