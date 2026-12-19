using SimpleTicketDesk.Application.Users.Dtos;

namespace SimpleTicketDesk.Web.ViewModels.Users;

// Admin users table ViewModel; wraps safe user projections without Identity password fields.
public sealed class UserListViewModel
{
    public IReadOnlyList<UserDto> Users { get; init; } = Array.Empty<UserDto>();
}
