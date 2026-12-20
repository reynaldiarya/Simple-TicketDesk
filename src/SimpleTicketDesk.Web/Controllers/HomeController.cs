using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Application.Dashboard;
using SimpleTicketDesk.Web.ViewModels;

namespace SimpleTicketDesk.Web.Controllers;

// Home and error pages controller; intentionally thin because no business logic belongs here.
[Authorize]
public class HomeController : Controller
{
    private readonly IDashboardService _dashboardService;

    public HomeController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    // Statistics are loaded only for admins (the service returns null for other roles); shortcuts stay role-aware in the view.
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var statistics = await _dashboardService.GetStatisticsAsync(cancellationToken);
        return View(statistics);
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
