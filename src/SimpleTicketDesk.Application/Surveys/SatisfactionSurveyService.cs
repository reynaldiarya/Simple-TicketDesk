using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Surveys.Dtos;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Surveys;

// Satisfaction survey business rules: closed ticket only, creator only, one submission, rating 1-5.
public sealed class SatisfactionSurveyService : ISatisfactionSurveyService
{
    private const int MaxCommentLength = 1000;

    private readonly ISatisfactionSurveyRepository _surveyRepository;
    private readonly ITicketRepository _ticketRepository;
    private readonly ICurrentUser _currentUser;

    public SatisfactionSurveyService(
        ISatisfactionSurveyRepository surveyRepository,
        ITicketRepository ticketRepository,
        ICurrentUser currentUser)
    {
        _surveyRepository = surveyRepository;
        _ticketRepository = ticketRepository;
        _currentUser = currentUser;
    }

    public Task<SatisfactionSurveyDto?> GetForTicketAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        if (ticketId <= 0 || !_currentUser.IsAuthenticated)
        {
            return Task.FromResult<SatisfactionSurveyDto?>(null);
        }

        return _surveyRepository.GetByTicketAsync(ticketId, cancellationToken);
    }

    public async Task<ServiceResult> SubmitAsync(
        int ticketId,
        int rating,
        string? comment,
        CancellationToken cancellationToken = default)
    {
        if (ticketId <= 0)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        if (!_currentUser.IsAuthenticated || string.IsNullOrEmpty(_currentUser.UserId))
        {
            return ServiceResult.Failure("You must be signed in to submit feedback.");
        }

        // Defense in depth: the controller is CustomerOnly, but an agent or admin account must never submit on a ticket.
        if (!_currentUser.IsInRole(AppRoles.Customer))
        {
            return ServiceResult.Failure("Only customers can submit satisfaction feedback.");
        }

        if (rating is < 1 or > 5)
        {
            return ServiceResult.Failure("Select a rating between 1 and 5.");
        }

        var trimmedComment = comment?.Trim();
        if (trimmedComment is { Length: 0 })
        {
            trimmedComment = null;
        }

        if (trimmedComment is not null && trimmedComment.Length > MaxCommentLength)
        {
            return ServiceResult.Failure($"Feedback must not exceed {MaxCommentLength} characters.");
        }

        // OwnedBy visibility doubles as the creator check: another customer's ticket behaves as not found.
        var ticket = await _ticketRepository.GetByIdAsync(
            ticketId,
            TicketVisibility.OwnedBy(_currentUser.UserId),
            cancellationToken);
        if (ticket is null)
        {
            return ServiceResult.Failure("Ticket not found.");
        }

        if (ticket.Status != TicketStatus.Closed)
        {
            return ServiceResult.Failure("Feedback can only be submitted after the ticket is closed.");
        }

        if (await _surveyRepository.ExistsForTicketAsync(ticketId, cancellationToken))
        {
            return ServiceResult.Failure("Feedback has already been submitted for this ticket.");
        }

        await _surveyRepository.AddAsync(
            new SatisfactionSurvey
            {
                TicketId = ticketId,
                CustomerUserId = _currentUser.UserId,
                Rating = rating,
                Comment = trimmedComment,
                SubmittedAt = DateTime.UtcNow
            },
            cancellationToken);
        await _surveyRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }
}
