using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Surveys.Dtos;

namespace SimpleTicketDesk.Application.Surveys;

// Customer feedback contract: only the ticket creator can rate a closed ticket, exactly once.
public interface ISatisfactionSurveyService
{
    Task<SatisfactionSurveyDto?> GetForTicketAsync(int ticketId, CancellationToken cancellationToken = default);

    Task<ServiceResult> SubmitAsync(
        int ticketId,
        int rating,
        string? comment,
        CancellationToken cancellationToken = default);
}
