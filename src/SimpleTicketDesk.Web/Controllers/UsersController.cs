using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Teams;
using SimpleTicketDesk.Application.Users;
using SimpleTicketDesk.Application.Users.Dtos;
using SimpleTicketDesk.Web.ViewModels.Users;

namespace SimpleTicketDesk.Web.Controllers;

// Admin user-role management: policy blocks non-admins, while IUserAdminService owns validation and self-demotion rules.
[Authorize(Policy = AppPolicies.AdminOnly)]
public class UsersController : Controller
{
    private readonly IUserAdminService _userAdminService;
    private readonly ITeamService _teamService;
    private readonly ICurrentUser _currentUser;

    public UsersController(
        IUserAdminService userAdminService,
        ITeamService teamService,
        ICurrentUser currentUser)
    {
        _userAdminService = userAdminService;
        _teamService = teamService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var users = await _userAdminService.GetAllAsync(cancellationToken);
        return View(new UserListViewModel { Users = users });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken = default)
    {
        var user = await _userAdminService.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        return View(await BuildFormModelAsync(user, user.Role, user.TeamId, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        string id,
        UserRoleFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var user = await _userAdminService.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildFormModelAsync(user, model.Role, model.TeamId, cancellationToken));
        }

        var roleResult = await _userAdminService.UpdateRoleAsync(
            id,
            model.Role,
            _currentUser.UserId ?? string.Empty,
            cancellationToken);
        if (!roleResult.Succeeded)
        {
            ModelState.AddModelError(string.Empty, roleResult.Error ?? "Role could not be updated.");
            return View(await BuildFormModelAsync(user, model.Role, model.TeamId, cancellationToken));
        }

        var teamResult = await _userAdminService.UpdateTeamAsync(id, model.TeamId, cancellationToken);
        if (!teamResult.Succeeded)
        {
            ModelState.AddModelError(string.Empty, teamResult.Error ?? "Team could not be updated.");
            return View(await BuildFormModelAsync(user, model.Role, model.TeamId, cancellationToken));
        }

        TempData["SuccessMessage"] =
            $"Role and team for {user.Email} updated successfully. Changes take effect the next time the user signs in.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<UserRoleFormViewModel> BuildFormModelAsync(
        UserDto user,
        string selectedRole,
        int? selectedTeamId,
        CancellationToken cancellationToken)
    {
        return new UserRoleFormViewModel
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = selectedRole,
            Roles = AppRoles.All,
            TeamId = selectedTeamId,
            Teams = await _teamService.GetAllAsync(includeInactive: true, cancellationToken)
        };
    }
}