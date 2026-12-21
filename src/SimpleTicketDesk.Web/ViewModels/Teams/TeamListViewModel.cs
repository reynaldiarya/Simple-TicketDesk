using SimpleTicketDesk.Application.Teams.Dtos;

namespace SimpleTicketDesk.Web.ViewModels.Teams;

// Admin list page model for teams/departments.
public sealed class TeamListViewModel
{
    public IReadOnlyList<TeamDto> Teams { get; init; } = Array.Empty<TeamDto>();
}
