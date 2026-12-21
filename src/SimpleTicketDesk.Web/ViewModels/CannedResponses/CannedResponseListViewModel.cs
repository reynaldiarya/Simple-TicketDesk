using SimpleTicketDesk.Application.CannedResponses.Dtos;

namespace SimpleTicketDesk.Web.ViewModels.CannedResponses;

// Admin list page model for canned responses, including inactive templates.
public sealed class CannedResponseListViewModel
{
    public IReadOnlyList<CannedResponseDto> Responses { get; init; } = Array.Empty<CannedResponseDto>();
}
