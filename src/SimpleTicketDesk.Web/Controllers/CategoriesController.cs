using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Teams;
using SimpleTicketDesk.Web.ViewModels.Categories;

namespace SimpleTicketDesk.Web.Controllers;

// Categories controller: CRUD for the parent entity required by tickets; management is restricted to Admins by policy.
[Authorize(Policy = AppPolicies.AdminOnly)]
public class CategoriesController : Controller
{
    private readonly ICategoryService _categoryService;
    private readonly ITeamService _teamService;

    public CategoriesController(ICategoryService categoryService, ITeamService teamService)
    {
        _categoryService = categoryService;
        _teamService = teamService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var categories = await _categoryService.GetAllAsync(cancellationToken);
        return View(new CategoryListViewModel { Categories = categories });
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken = default)
    {
        var model = new CategoryFormViewModel();
        await PopulateTeamsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            await PopulateTeamsAsync(model, cancellationToken);
            return View(model);
        }

        var result = await _categoryService.CreateAsync(model.Name, model.IsActive, model.TeamId, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Category could not be created.");
            await PopulateTeamsAsync(model, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = "Category created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryService.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        var model = new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            TeamId = category.TeamId,
            IsActive = category.IsActive
        };
        await PopulateTeamsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        model.Id = id;

        if (!ModelState.IsValid)
        {
            await PopulateTeamsAsync(model, cancellationToken);
            return View(model);
        }

        var result =
            await _categoryService.UpdateAsync(id, model.Name, model.IsActive, model.TeamId, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Category could not be updated.");
            await PopulateTeamsAsync(model, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = "Category updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryService.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        return View(category);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken = default)
    {
        var result = await _categoryService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error ?? "Category could not be deleted.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Category deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateTeamsAsync(CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        // Inactive teams stay visible so an existing assignment can be recognized and kept.
        model.Teams = await _teamService.GetAllAsync(includeInactive: true, cancellationToken);
    }
}