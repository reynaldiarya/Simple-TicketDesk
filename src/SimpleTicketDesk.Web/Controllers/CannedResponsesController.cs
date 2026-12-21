using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Application.CannedResponses;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Web.ViewModels.CannedResponses;

namespace SimpleTicketDesk.Web.Controllers;

// Canned responses controller: admin-only CRUD for reply templates used by agents on the ticket detail page.
[Authorize(Policy = AppPolicies.AdminOnly)]
public class CannedResponsesController : Controller
{
    private readonly ICannedResponseService _cannedResponseService;

    public CannedResponsesController(ICannedResponseService cannedResponseService)
    {
        _cannedResponseService = cannedResponseService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var responses = await _cannedResponseService.GetAllAsync(includeInactive: true, cancellationToken);
        return View(new CannedResponseListViewModel { Responses = responses });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CannedResponseFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CannedResponseFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result =
            await _cannedResponseService.CreateAsync(model.Title, model.Body, model.IsActive, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Canned response could not be created.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Canned response created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var response = await _cannedResponseService.GetByIdAsync(id, cancellationToken);
        if (response is null)
        {
            return NotFound();
        }

        return View(new CannedResponseFormViewModel
        {
            Id = response.Id,
            Title = response.Title,
            Body = response.Body,
            IsActive = response.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CannedResponseFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        model.Id = id;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result =
            await _cannedResponseService.UpdateAsync(id, model.Title, model.Body, model.IsActive, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Canned response could not be updated.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Canned response updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var response = await _cannedResponseService.GetByIdAsync(id, cancellationToken);
        if (response is null)
        {
            return NotFound();
        }

        return View(response);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken = default)
    {
        var result = await _cannedResponseService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error ?? "Canned response could not be deleted.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Canned response deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}