using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Services;

namespace ProjectAma.Web.Controllers;

[Authorize]
public class ImportController(BackupService backup) : Controller
{
    private const int MaxBytes = 10 * 1024 * 1024;

    [HttpGet]
    public IActionResult Index() => View(model: null);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxBytes + 100_000)]
    public async Task<IActionResult> Index(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return View(new ImportResult { Error = "Choose a JSON file first." });

        if (file.Length > MaxBytes)
            return View(new ImportResult { Error = "The file is larger than 10 MB." });

        await using var stream = file.OpenReadStream();
        return View(await backup.ImportAsync(User.GetUserId(), stream));
    }
}
