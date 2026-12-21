namespace SimpleTicketDesk.Application.Surveys.Dtos;

// Read model for a submitted satisfaction survey shown on the ticket detail page.
public sealed class SatisfactionSurveyDto
{
    public int Id { get; init; }

    public int TicketId { get; init; }

    public int Rating { get; init; }

    public string? Comment { get; init; }

    public string CustomerName { get; init; } = string.Empty;

    public DateTime SubmittedAt { get; init; }
}
