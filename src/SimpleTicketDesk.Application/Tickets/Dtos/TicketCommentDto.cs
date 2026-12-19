namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Read model for one message in the ticket conversation; internal notes only reach staff callers.
public sealed class TicketCommentDto
{
    public int Id { get; init; }

    public string AuthorName { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;

    public bool IsInternal { get; init; }

    public DateTime CreatedAt { get; init; }

    public IReadOnlyList<AttachmentDto> Attachments { get; init; } = Array.Empty<AttachmentDto>();
}
