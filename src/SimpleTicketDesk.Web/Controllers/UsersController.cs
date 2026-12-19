using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Users;
using SimpleTicketDesk.Application.Users.Dtos;
using SimpleTicketDesk.Web.ViewModels.Users;

namespace SimpleTicketDesk.Web.Controllers;

// Admin user-role management: policy blocks non-admins, while IUserAdminService owns validation and self-demotion rules.
[Authorize(Policy = AppPolicies.AdminOnly)]
public class UsersController : Controller
{
    private readonly IUserAdminService _userAdminService;
    private readonly ICurrentUser _currentUser;

    public UsersController(IUserAdminService userAdminService, ICurrentUser currentUser)
    {
        _userAdminService = userAdminService;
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

        return View(BuildFormModel(user, user.Role));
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
            return View(BuildFormModel(user, model.Role));
        }

        var result = await _userAdminService.UpdateRoleAsync(
            id,
            model.Role,
            _currentUser.UserId ?? string.Empty,
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Role could not be updated.");
            return View(BuildFormModel(user, model.Role));
        }

        TempData["SuccessMessage"] = $"Role for {user.Email} updated successfully. It takes effect the next time the user signs in.";
        return RedirectToAction(nameof(Index));
    }

    private static UserRoleFormViewModel BuildFormModel(UserDto user, string selectedRole)
    {
        return new UserRoleFormViewModel
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = selectedRole,
            Roles = AppRoles.All
        };
    }
}
