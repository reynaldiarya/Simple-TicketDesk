using SimpleTicketDesk.Application.Audit.Dtos;
using SimpleTicketDesk.Application.Common;

namespace SimpleTicketDesk.Web.ViewModels.AuditLogs;

// Audit log ViewModel: pagination result plus a page-number window so the admin table stays compact.
public sealed class AuditLogListViewModel
{
    public PagedResult<AuditLogDto> Result { get; init; } = new();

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
