using SimpleTicketDesk.Application.Common;
using SimpleTicketDesk.Application.Tickets.Dtos;

namespace SimpleTicketDesk.Web.ViewModels.Tickets;

// ViewModel daftar tiket: menyimpan hasil pagination + kata kunci agar form pencarian tetap terisi.
public sealed class TicketListViewModel
{
    public PagedResult<TicketListItemDto> Result { get; init; } = new();

    public string? Search { get; init; }

    // Jendela nomor halaman di sekitar halaman aktif agar 10.000 tiket tidak menghasilkan 1.000 link pagination.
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
