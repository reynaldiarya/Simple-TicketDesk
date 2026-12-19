using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Users;
using SimpleTicketDesk.Application.Users.Dtos;

namespace SimpleTicketDesk.Infrastructure.Identity;

// Admin user-role service backed by Identity's UserManager; validates role names and blocks self-demotion.
public sealed class UserAdminService : IUserAdminService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserAdminService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(user => user.FullName)
            .ThenBy(user => user.Email)
            .ToListAsync(cancellationToken);

        var result = new List<UserDto>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(ToDto(user, roles.FirstOrDefault()));
        }

        return result;
    }

    public async Task<UserDto?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return ToDto(user, roles.FirstOrDefault());
    }

    public async Task<IReadOnlyList<UserDto>> GetAgentsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Identity stores role membership in join tables, so GetUsersInRoleAsync is the reliable directory query.
        var agents = await _userManager.GetUsersInRoleAsync(AppRoles.Agent);
        return agents
            .OrderBy(user => user.FullName)
            .ThenBy(user => user.Email)
            .Select(user => ToDto(user, AppRoles.Agent))
            .ToList();
    }

    public async Task<ServiceResult> UpdateRoleAsync(
        string userId,
        string role,
        string currentUserId,
        CancellationToken cancellationToken = default)
    {
        if (!AppRoles.All.Contains(role))
        {
            return ServiceResult.Failure("Role is invalid.");
        }

        // Guards against an admin locking themselves out of user management by removing their own Admin role.
        if (string.Equals(userId, currentUserId, StringComparison.Ordinal) && role != AppRoles.Admin)
        {
            return ServiceResult.Failure("You cannot remove your own admin role.");
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult.Failure("User not found.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count == 1 && currentRoles[0] == role)
        {
            return ServiceResult.Success();
        }

        if (currentRoles.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                return ServiceResult.Failure(DescribeErrors(removeResult, "The user's current role could not be changed."));
            }
        }

        var addResult = await _userManager.AddToRoleAsync(user, role);
        if (!addResult.Succeeded)
        {
            return ServiceResult.Failure(DescribeErrors(addResult, "The new role could not be assigned."));
        }

        return ServiceResult.Success();
    }

    private static UserDto ToDto(ApplicationUser user, string? role)
    {
        return new UserDto
        {
            Id = user.Id,
            FullName = string.IsNullOrWhiteSpace(user.FullName) ? (user.Email ?? "Unknown") : user.FullName,
            Email = user.Email ?? string.Empty,
            Role = role ?? AppRoles.Customer
        };
    }

    private static string DescribeErrors(IdentityResult result, string fallback)
    {
        return result.Errors.FirstOrDefault()?.Description ?? fallback;
    }
}
