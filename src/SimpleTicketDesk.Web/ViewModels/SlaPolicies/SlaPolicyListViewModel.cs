using SimpleTicketDesk.Application.Sla.Dtos;

namespace SimpleTicketDesk.Web.ViewModels.SlaPolicies;

// View model for the admin SLA policy page; one editable form per priority.
public sealed class SlaPolicyListViewModel
{
    public IReadOnlyList<SlaPolicyDto> Policies { get; init; } = Array.Empty<SlaPolicyDto>();
}
