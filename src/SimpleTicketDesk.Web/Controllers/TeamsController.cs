using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Teams;
using SimpleTicketDesk.Web.ViewModels.Teams;

namespace SimpleTicketDesk.Web.Controllers;

// Teams controller: admin-only CRUD for departments that own categories and work separate ticket queues.
[Authorize(Policy = AppPolicies.AdminOnly)]
public class TeamsController : Controller
{
    private readonly ITeamService _teamService;

    public TeamsController(ITeamService teamService)
    {
        _teamService = teamService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var teams = await _teamService.GetAllAsync(includeInactive: true, cancellationToken);
        return View(new TeamListViewModel { Teams = teams });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new TeamFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TeamFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _teamService.CreateAsync(model.Name, model.Description, model.IsActive, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Team could not be created.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Team created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var team = await _teamService.GetByIdAsync(id, cancellationToken);
        if (team is null)
        {
            return NotFound();
        }

        return View(new TeamFormViewModel
        {
            Id = team.Id,
            Name = team.Name,
            Description = team.Description,
            IsActive = team.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TeamFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        model.Id = id;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result =
            await _teamService.UpdateAsync(id, model.Name, model.Description, model.IsActive, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Team could not be updated.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Team updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var team = await _teamService.GetByIdAsync(id, cancellationToken);
        if (team is null)
        {
            return NotFound();
        }

        return View(team);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken = default)
    {
        var result = await _teamService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error ?? "Team could not be deleted.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Team deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}