using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Domain.Enums;
using SimpleTicketDesk.Web.ViewModels.Tickets;

namespace SimpleTicketDesk.Web.Controllers;

// Tickets controller: only maps HTTP to services and views; business rules and row visibility live in ITicketService.
[Authorize]
public class TicketsController : Controller
{
    private const int DefaultPageSize = 10;

    private readonly ITicketService _ticketService;
    private readonly ICategoryService _categoryService;

    public TicketsController(ITicketService ticketService, ICategoryService categoryService)
    {
        _ticketService = ticketService;
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.GetPagedAsync(
            new TicketFilter
            {
                Search = search,
                Page = page,
                PageSize = DefaultPageSize
            },
            cancellationToken);

        return View(new TicketListViewModel
        {
            Result = result,
            Search = search?.Trim()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketService.GetDetailsAsync(id, cancellationToken);
        if (ticket is null)
        {
            return NotFound();
        }

        return View(ticket);
    }

    [HttpGet]
    [Authorize(Policy = AppPolicies.CustomerOnly)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken = default)
    {
        var model = new TicketFormViewModel
        {
            Priority = TicketPriority.Medium
        };

        await PopulateCategoriesAsync(model, includeInactive: false, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.CustomerOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TicketFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(model, includeInactive: false, cancellationToken);
            return View(model);
        }

        var result = await _ticketService.CreateAsync(
            new CreateTicketRequest
            {
                Title = model.Title,
                Description = model.Description,
                CategoryId = model.CategoryId,
                Priority = model.Priority
            },
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Ticket could not be created.");
            await PopulateCategoriesAsync(model, includeInactive: false, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = "Ticket created successfully.";
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketService.GetDetailsAsync(id, cancellationToken);
        if (ticket is null)
        {
            return NotFound();
        }

        var model = new TicketFormViewModel
        {
            Id = ticket.Id,
            TicketNumber = ticket.TicketNumber,
            Title = ticket.Title,
            Description = ticket.Description,
            CategoryId = ticket.CategoryId,
            Priority = ticket.Priority
        };

        await PopulateCategoriesAsync(model, includeInactive: true, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TicketFormViewModel model, CancellationToken cancellationToken = default)
    {
        model.Id = id;

        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(model, includeInactive: true, cancellationToken);
            return View(model);
        }

        var result = await _ticketService.UpdateAsync(
            new UpdateTicketRequest
            {
                Id = id,
                Title = model.Title,
                Description = model.Description,
                CategoryId = model.CategoryId,
                Priority = model.Priority
            },
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Ticket could not be updated.");
            await PopulateCategoriesAsync(model, includeInactive: true, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = "Ticket updated successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketService.GetDetailsAsync(id, cancellationToken);
        if (ticket is null)
        {
            return NotFound();
        }

        return View(ticket);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error ?? "Ticket could not be deleted.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "Ticket deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCategoriesAsync(
        TicketFormViewModel model,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetAllAsync(cancellationToken);

        model.Categories = includeInactive
            ? categories
            : categories.Where(category => category.IsActive).ToList();
    }
}
