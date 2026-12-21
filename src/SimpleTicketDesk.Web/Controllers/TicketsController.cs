using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SimpleTicketDesk.Application.Attachments;
using SimpleTicketDesk.Application.Categories;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Application.Surveys;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Tickets.Dtos;
using SimpleTicketDesk.Domain.Enums;
using SimpleTicketDesk.Web.Controllers.Api;
using SimpleTicketDesk.Web.Helpers;
using SimpleTicketDesk.Web.ViewModels.Tickets;

namespace SimpleTicketDesk.Web.Controllers;

// Tickets controller: only maps HTTP to services and views; business rules, state machine, and row visibility live in ITicketService.
[Authorize]
public class TicketsController : Controller
{
    private const int DefaultPageSize = 10;

    private readonly ITicketService _ticketService;
    private readonly ICategoryService _categoryService;
    private readonly ISatisfactionSurveyService _surveyService;
    private readonly AttachmentOptions _attachmentOptions;

    public TicketsController(
        ITicketService ticketService,
        ICategoryService categoryService,
        ISatisfactionSurveyService surveyService,
        IOptions<AttachmentOptions> attachmentOptions)
    {
        _ticketService = ticketService;
        _categoryService = categoryService;
        _surveyService = surveyService;
        _attachmentOptions = attachmentOptions.Value;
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

        var uploads = await ReadAttachmentUploadsAsync(model.Files, cancellationToken);

        var result = await _ticketService.CreateAsync(
            new CreateTicketRequest
            {
                Title = model.Title,
                Description = model.Description,
                CategoryId = model.CategoryId,
                Priority = model.Priority,
                Attachments = uploads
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
    public async Task<IActionResult> Edit(int id, TicketFormViewModel model,
        CancellationToken cancellationToken = default)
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, TicketStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Select a valid status transition.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _ticketService.ChangeStatusAsync(
            new ChangeTicketStatusRequest
            {
                TicketId = id,
                NewStatus = newStatus
            },
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error ?? "Ticket status could not be updated.";
        }
        else
        {
            TempData["SuccessMessage"] = $"Ticket status updated to {newStatus.ToLabel()}.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Take(int id, CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.TakeAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error ?? "Ticket could not be taken.";
        }
        else
        {
            TempData["SuccessMessage"] = "Ticket assigned to you.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.AdminOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignAgent(int id, string? agentUserId,
        CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.AssignAgentAsync(id, agentUserId ?? string.Empty, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error ?? "Ticket could not be assigned.";
        }
        else
        {
            TempData["SuccessMessage"] = "Agent assigned successfully.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int id, CommentFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var isAjax = string.Equals(Request.Headers.XRequestedWith, "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase);

        if (!ModelState.IsValid)
        {
            var errorMessage = ModelState.Values
                                   .SelectMany(entry => entry.Errors)
                                   .Select(error => error.ErrorMessage)
                                   .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message))
                               ?? "Comment could not be posted.";

            if (isAjax)
            {
                return BadRequest(new { succeeded = false, error = errorMessage });
            }

            TempData["ErrorMessage"] = errorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        var uploads = await ReadAttachmentUploadsAsync(model.Files, cancellationToken);
        var result = await _ticketService.AddCommentAsync(
            new AddCommentRequest
            {
                TicketId = id,
                Body = model.Body,
                IsInternal = model.IsInternal,
                Attachments = uploads
            },
            cancellationToken);

        if (!result.Succeeded)
        {
            var errorMessage = result.Error ?? "Comment could not be posted.";
            if (isAjax)
            {
                return BadRequest(new { succeeded = false, error = errorMessage });
            }

            TempData["ErrorMessage"] = errorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        var successMessage = model.IsInternal ? "Internal note added successfully." : "Comment added successfully.";
        if (isAjax)
        {
            var updated = await _ticketService.GetDetailsAsync(id, cancellationToken);
            return Ok(new
            {
                succeeded = true,
                message = successMessage,
                ticket = updated is null ? null : TicketsApiController.ToApiDetails(updated)
            });
        }

        TempData["SuccessMessage"] = successMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.CustomerOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitSurvey(int id, SurveyFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values
                                           .SelectMany(entry => entry.Errors)
                                           .Select(error => error.ErrorMessage)
                                           .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message))
                                       ?? "Select a valid rating.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _surveyService.SubmitAsync(id, model.Rating, model.Comment, cancellationToken);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "Thank you for your feedback.";
        }
        else
        {
            TempData["ErrorMessage"] = result.Error ?? "Feedback could not be submitted.";
        }

        return RedirectToAction(nameof(Details), new { id });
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

    // Converts IFormFile uploads into transport-neutral byte payloads while avoiding buffering files already over the size limit.
    private async Task<IReadOnlyList<AttachmentUpload>> ReadAttachmentUploadsAsync(
        IReadOnlyList<IFormFile>? files,
        CancellationToken cancellationToken)
    {
        if (files is null || files.Count == 0)
        {
            return Array.Empty<AttachmentUpload>();
        }

        var uploads = new List<AttachmentUpload>(files.Count);
        foreach (var file in files)
        {
            if (file is null)
            {
                continue;
            }

            // Empty file inputs are submitted as a zero-length part with no file name; skip only that placeholder.
            if (file.Length == 0 && string.IsNullOrWhiteSpace(file.FileName))
            {
                continue;
            }

            byte[] content;
            if (file.Length > 0 && file.Length <= _attachmentOptions.MaxFileSizeBytes)
            {
                using var memory = new MemoryStream();
                await file.CopyToAsync(memory, cancellationToken);
                content = memory.ToArray();
            }
            else
            {
                // The policy rejects oversized/empty uploads using Length alone, so never buffer them here.
                content = Array.Empty<byte>();
            }

            uploads.Add(new AttachmentUpload
            {
                FileName = file.FileName,
                ContentType = file.ContentType,
                Length = file.Length,
                Content = content
            });
        }

        return uploads;
    }
}