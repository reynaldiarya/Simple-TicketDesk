using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Sla;
using SimpleTicketDesk.Application.Sla.Dtos;
using SimpleTicketDesk.Web.ViewModels.SlaPolicies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Domain.Enums;
using SimpleTicketDesk.Web.Helpers;

namespace SimpleTicketDesk.Web.Controllers;

// Admin-only screen for the per-priority SLA targets used when tickets are created (PRD 7.5).
[Authorize(Policy = AppPolicies.AdminOnly)]
public class SlaPoliciesController : Controller
{
    private readonly ISlaPolicyService _slaPolicyService;

    public SlaPoliciesController(ISlaPolicyService slaPolicyService)
    {
        _slaPolicyService = slaPolicyService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var policies = await _slaPolicyService.GetAllAsync(cancellationToken);
        return View(new SlaPolicyListViewModel { Policies = policies });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(UpdateSlaPolicyRequest request, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Enter valid SLA target values.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _slaPolicyService.UpdateAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error ?? "SLA policy could not be updated.";
        }
        else
        {
            TempData["SuccessMessage"] = $"SLA policy for {request.Priority.ToLabel()} priority updated successfully.";
        }

        return RedirectToAction(nameof(Index));
    }
}
