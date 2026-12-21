using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets.Dtos;

namespace SimpleTicketDesk.Application.Tickets;

// Ticket business-rule contract called by controllers; all important validation and workflow rules live in the service.
public interface ITicketService
{
    Task<PagedResult<TicketListItemDto>> GetPagedAsync(TicketFilter filter,
        CancellationToken cancellationToken = default);

    Task<TicketDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(CreateTicketRequest request, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(UpdateTicketRequest request, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult> ChangeStatusAsync(ChangeTicketStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> TakeAsync(int ticketId, CancellationToken cancellationToken = default);

    Task<ServiceResult> AssignAgentAsync(int ticketId, string agentUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> AddCommentAsync(AddCommentRequest request, CancellationToken cancellationToken = default);

    Task<AttachmentDownloadDto?> GetAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default);
}