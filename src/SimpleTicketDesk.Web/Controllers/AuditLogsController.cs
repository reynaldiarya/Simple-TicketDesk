using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Application.Audit;
using SimpleTicketDesk.Application.Security;
using SimpleTicketDesk.Web.ViewModels.AuditLogs;

namespace SimpleTicketDesk.Web.Controllers;

// Admin-only audit log page; paging and role fail-closed live in IAuditLogService.
[Authorize(Policy = AppPolicies.AdminOnly)]
public class AuditLogsController : Controller
{
    private const int PageSize = 20;

    private readonly IAuditLogService _auditLogService;

    public AuditLogsController(IAuditLogService auditLogService)
    {
        _auditLogService = auditLogService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default)
    {
        var result = await _auditLogService.GetPagedAsync(page, PageSize, cancellationToken);
        return View(new AuditLogListViewModel { Result = result });
    }
}
