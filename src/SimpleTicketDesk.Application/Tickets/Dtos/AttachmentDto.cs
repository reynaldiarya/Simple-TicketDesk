namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Read model for a file attached to a ticket or comment; the actual bytes are downloaded through /Attachments/Download.
public sealed class AttachmentDto
{
    public int Id { get; init; }

    public int? CommentId { get; init; }

    public string FileName { get; init; } = string.Empty;

    public string ContentType { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public DateTime CreatedAt { get; init; }
}
