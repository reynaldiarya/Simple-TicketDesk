namespace SimpleTicketDesk.Application.Tickets.Dtos;

// Parameter pencarian dan pagination daftar tiket; pencarian dasar Tahap 1 hanya kata kunci.
public sealed class TicketFilter
{
    public string? Search { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;
}
