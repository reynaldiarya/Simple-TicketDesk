using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Users.Dtos;

namespace SimpleTicketDesk.Application.Users;

// Admin-only user role management contract (assign Customer, Agent, or Admin roles).
public interface IUserAdminService
{
    Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<UserDto?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    // Used by ticket assignment to list only Agent-role users.
    Task<IReadOnlyList<UserDto>> GetAgentsAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateRoleAsync(
        string userId,
        string role,
        string currentUserId,
        CancellationToken cancellationToken = default);

    // Assigns or clears the user's team; null moves the user back to the general queue.
    Task<ServiceResult> UpdateTeamAsync(
        string userId,
        int? teamId,
        CancellationToken cancellationToken = default);
}
