using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProjectAma.Web.Models;
using Microsoft.EntityFrameworkCore;
using ProjectAma.Infrastructure.Data;

namespace ProjectAma.Web.Controllers
{
    public class HomeController(AppDbContext db) : Controller
    {

        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel
            {
                PlannedCount = await db.Questions.CountAsync(q => q.PlanOrder != null),
                TodayQuestions = await db.Questions
                    .Include(q => q.Topic)
                    .Where(q => q.PlanOrder >= 1 && q.PlanOrder <= 4)
                    .OrderBy(q => q.PlanOrder)
                    .ToListAsync()
            };

            return View(model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
