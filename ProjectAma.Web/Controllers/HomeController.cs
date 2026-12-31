using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Models;
using ProjectAma.Web.Services;

namespace ProjectAma.Web.Controllers;

public class HomeController(DashboardService dashboard, PlanService plan) : Controller
{
    public async Task<IActionResult> Index(Level level = Level.Starter)
    {
        if (User.Identity?.IsAuthenticated == true)
            return View(new DashboardViewModel { Dashboard = await dashboard.GetAsync(User.GetUserId()) });

        if (!Enum.IsDefined(level))
            level = Level.Starter;

        return View(new DashboardViewModel { Preview = await plan.GetPreviewAsync(level) });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // 404 and similar answers, shown in the site's own design.
    // [FromRoute]: after a failed POST the form is still there, and its "id" would win otherwise.
    public new IActionResult StatusCode([FromRoute] int id)
    {
        // Anyone can type this address. A number that is no error code would break the answer.
        if (id is < 400 or > 599)
            id = StatusCodes.Status404NotFound;

        Response.StatusCode = id;
        return View(id);
    }
}
