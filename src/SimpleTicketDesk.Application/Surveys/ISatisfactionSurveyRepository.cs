using SimpleTicketDesk.Application.Surveys.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Surveys;

// Satisfaction survey data-access contract; one survey per ticket is enforced by a unique index and checked here first.
public interface ISatisfactionSurveyRepository
{
    Task<SatisfactionSurveyDto?> GetByTicketAsync(int ticketId, CancellationToken cancellationToken);

    Task<bool> ExistsForTicketAsync(int ticketId, CancellationToken cancellationToken);

    Task AddAsync(SatisfactionSurvey survey, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
