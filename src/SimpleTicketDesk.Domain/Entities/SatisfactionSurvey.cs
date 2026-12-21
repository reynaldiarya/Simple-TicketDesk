namespace SimpleTicketDesk.Domain.Entities;

// One post-closure satisfaction rating (1-5) submitted by the customer who created the ticket.
public class SatisfactionSurvey
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public Ticket? Ticket { get; set; }

    public string CustomerUserId { get; set; } = string.Empty;

    public int Rating { get; set; }

    public string? Comment { get; set; }

    public DateTime SubmittedAt { get; set; }
}
