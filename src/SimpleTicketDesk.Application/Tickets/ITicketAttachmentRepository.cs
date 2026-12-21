using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Entities;

namespace SimpleTicketDesk.Application.Tickets;

// Metadata-only data access for attachments; download authorization joins against the visible ticket scope.
public interface ITicketAttachmentRepository
{
    Task<IReadOnlyList<AttachmentDto>> GetByTicketAsync(int ticketId, bool includeInternal,
        CancellationToken cancellationToken);

    Task<StoredAttachment?> GetForDownloadAsync(
        int attachmentId,
        TicketVisibility visibility,
        bool includeInternal,
        CancellationToken cancellationToken);

    Task AddAsync(Attachment attachment, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}