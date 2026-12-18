using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets.Dtos;

namespace SimpleTicketDesk.Web.ViewModels.Tickets;

// Ticket list ViewModel: holds the pagination result and keyword so the search form stays populated.
public sealed class TicketListViewModel
{
    public PagedResult<TicketListItemDto> Result { get; init; } = new();

    public string? Search { get; init; }

    // Page-number window around the active page so 10,000 tickets do not produce 1,000 pagination links.
    public IEnumerable<int> VisiblePages
    {
        get
        {
            var totalPages = Result.TotalPages;
            if (totalPages == 0)
            {
                yield break;
            }

            var start = Math.Max(1, Result.Page - 2);
            var end = Math.Min(totalPages, Result.Page + 2);

            for (var page = start; page <= end; page++)
            {
                yield return page;
            }
        }
    }
}
