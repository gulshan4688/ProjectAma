using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Services;

namespace ProjectAma.Web.Controllers;

[Authorize]
public class PlanController(PlanService plan, ProgressService progress) : Controller
{
    public async Task<IActionResult> Index(int? week)
    {
        return View(await plan.GetWeekAsync(User.GetUserId(), week));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DayDone(int day, int week)
    {
        if (!await progress.ToggleDayDoneAsync(User.GetUserId(), day))
            return NotFound();

        return RedirectToAction("Index", null, new { week }, $"day-{day}");
    }
}
