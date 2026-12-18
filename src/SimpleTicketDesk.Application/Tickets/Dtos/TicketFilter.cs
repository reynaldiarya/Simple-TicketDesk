namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Ticket list search and pagination parameters; Stage 1 basic search only supports a keyword.
public sealed class TicketFilter
{
    public string? Search { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;
}
