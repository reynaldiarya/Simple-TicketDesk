using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Domain.Enums;

namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Input contract for creating a ticket from Web to the service; the service always sets the initial Open status.
public sealed class CreateTicketRequest
{
    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public int CategoryId { get; init; }

    public TicketPriority Priority { get; init; }

    public IReadOnlyList<AttachmentUpload> Attachments { get; init; } = Array.Empty<AttachmentUpload>();
}
