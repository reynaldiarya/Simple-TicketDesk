using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Application.Tickets;

namespace SimpleTicketDesk.Web.Controllers;

// Attachment downloads always pass through this authorized action; files live outside wwwroot and are hidden with 404 when out of scope.
[Authorize]
public class AttachmentsController : Controller
{
    private readonly ITicketService _ticketService;

    public AttachmentsController(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    [HttpGet]
    public async Task<IActionResult> Download(int id, CancellationToken cancellationToken = default)
    {
        var file = await _ticketService.GetAttachmentAsync(id, cancellationToken);
        if (file is null)
        {
            // Same 404 for missing, soft-deleted, other-customer, and internal-note attachments to avoid leaking existence.
            return NotFound();
        }

        // Browsers must not sniff uploaded bytes into a different content type when served back.
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(file.Content, file.ContentType, file.FileName);
    }
}
