using SimpleTicketDesk.Application.Attachments;

namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Input contract for posting a public reply or staff-only internal note with optional attachments.
public sealed class AddCommentRequest
{
    public int TicketId { get; init; }

    public string Body { get; init; } = string.Empty;

    public bool IsInternal { get; init; }

    public IReadOnlyList<AttachmentUpload> Attachments { get; init; } = Array.Empty<AttachmentUpload>();
}
