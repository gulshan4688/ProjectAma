using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectAma.Infrastructure.Data;
using ProjectAma.Infrastructure.Identity;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Models;
using ProjectAma.Web.Services;

namespace ProjectAma.Web.Controllers;

[Authorize]
public class SettingsController(
    AppDbContext db,
    SettingsService settingsService,
    BackupService backup,
    AccountDataService accountData,
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.GetUserId();
        var settings = await settingsService.GetAsync(userId);

        return View(new SettingsViewModel
        {
            Level = settings.Level,
            StartDate = settings.StartDate,
            Intervals = string.Join(", ", settings.Intervals),
            DailyQuestions = settings.DailyQuestions,
            WeeklyQuestions = settings.WeeklyQuestions,
            DailyRevisions = settings.DailyRevisions,
            WeeklyRevisions = settings.WeeklyRevisions,
            Hidden = await GetHiddenAsync(userId)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SettingsViewModel model)
    {
        var userId = User.GetUserId();
        var intervals = SettingsService.ParseIntervals(model.Intervals);

        if (intervals is null)
            ModelState.AddModelError(nameof(model.Intervals), "Write 1 to 12 numbers from 1 to 365, for example 1, 3, 7, 14, 30.");

        if (model.StartDate.Year is < 2000 or > 2100)
            ModelState.AddModelError(nameof(model.StartDate), "Choose a real start date.");

        if (!ModelState.IsValid)
        {
            model.Hidden = await GetHiddenAsync(userId);
            return View(model);
        }

        var settings = await settingsService.GetAsync(userId);
        settings.StartDate = model.StartDate;
        settings.Intervals = intervals!;
        settings.DailyQuestions = model.DailyQuestions;
        settings.WeeklyQuestions = model.WeeklyQuestions;
        settings.DailyRevisions = model.DailyRevisions;
        settings.WeeklyRevisions = model.WeeklyRevisions;

        // A new level also sets its own question targets.
        if (settings.Level != model.Level)
            SettingsService.SetLevel(settings, model.Level);

        await settingsService.SaveAsync(settings);

        TempData["Message"] = "Settings saved.";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Export()
    {
        var file = await backup.ExportAsync(User.GetUserId());
        return File(file, "application/json", $"projectama-backup-{DateTime.UtcNow:yyyy-MM-dd}.json");
    }

    [HttpGet]
    public IActionResult Password() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Password(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        TempData["Message"] = "Password changed.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reset(string? confirm)
    {
        // The user has to type RESET, so one wrong click can't wipe the progress.
        if (confirm != "RESET")
        {
            TempData["Error"] = "Type RESET to confirm. Nothing was changed.";
            return RedirectToAction("Index");
        }

        await accountData.ResetProgressAsync(User.GetUserId());
        TempData["Message"] = "All progress was reset.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Delete() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(DeleteAccountViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        if (!await userManager.CheckPasswordAsync(user, model.Password))
        {
            ModelState.AddModelError(string.Empty, "Wrong password. Nothing was deleted.");
            return View(model);
        }

        await signInManager.SignOutAsync();
        await accountData.DeleteAccountAsync(user.Id);
        return RedirectToAction("Index", "Home");
    }

    private Task<List<core.Entities.Question>> GetHiddenAsync(string userId) =>
        db.Progress
            .AsNoTracking()
            .Where(p => p.UserId == userId && p.IsHidden)
            .Select(p => p.Question)
            .OrderBy(q => q.Title)
            .ToListAsync();
}
