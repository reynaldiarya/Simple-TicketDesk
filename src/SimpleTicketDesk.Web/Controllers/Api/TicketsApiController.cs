using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets;
using SimpleTicketDesk.Application.Tickets.Dtos;

namespace SimpleTicketDesk.Web.Controllers.Api;

// Read-only REST API over the same ticket service as the MVC pages, so visibility and internal-note filtering cannot drift.
[ApiController]
[Route("api/tickets")]
[Authorize]
public sealed class TicketsApiController : ControllerBase
{
    private readonly ITicketService _ticketService;

    public TicketsApiController(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    // GET /api/tickets: customers get their own tickets, agents get the unassigned queue plus their assignments, admins get all.
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TicketListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<TicketListItemDto>>> GetTickets(
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _ticketService.GetPagedAsync(
            new TicketFilter
            {
                Search = search,
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);

        return Ok(result);
    }

    // GET /api/tickets/{id}: 404 hides tickets outside the caller's visibility scope, including other customers' tickets.
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TicketApiDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketApiDetailsDto>> GetTicket(int id,
        CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketService.GetDetailsAsync(id, cancellationToken);
        if (ticket is null)
        {
            return NotFound();
        }

        return Ok(ToApiDetails(ticket));
    }

    // Maps the shared read model to an API-only shape that leaves out UI workflow flags and staff-only agent pickers.
    internal static TicketApiDetailsDto ToApiDetails(TicketDetailsDto ticket)
    {
        return new TicketApiDetailsDto
        {
            Id = ticket.Id,
            TicketNumber = ticket.TicketNumber,
            Title = ticket.Title,
            Description = ticket.Description,
            CategoryId = ticket.CategoryId,
            CategoryName = ticket.CategoryName,
            CreatedByName = ticket.CreatedByName,
            Priority = ticket.Priority,
            Status = ticket.Status,
            CreatedAt = ticket.CreatedAt,
            UpdatedAt = ticket.UpdatedAt,
            FirstResponseDueAt = ticket.FirstResponseDueAt,
            ResolutionDueAt = ticket.ResolutionDueAt,
            FirstRespondedAt = ticket.FirstRespondedAt,
            ResolvedAt = ticket.ResolvedAt,
            IsSlaBreached = ticket.IsSlaBreached,
            SlaBreachedAt = ticket.SlaBreachedAt,
            AssignedAgentId = ticket.AssignedAgentId,
            AssignedAgentName = ticket.AssignedAgentName,
            Attachments = ticket.Attachments,
            Comments = ticket.Comments,
            AuditLogs = ticket.AuditLogs
        };
    }
}