using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SimpleTicketDesk.Web.ViewModels;

namespace SimpleTicketDesk.Web.Controllers;

// Home and error pages controller; intentionally thin because no business logic belongs here.
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
