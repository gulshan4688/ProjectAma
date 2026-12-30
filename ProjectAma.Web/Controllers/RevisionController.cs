using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Models;
using ProjectAma.Web.Services;

namespace ProjectAma.Web.Controllers;

[Authorize]
public class RevisionController(RevisionService revisions, ProgressService progress) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = User.GetUserId();
        return View(new RevisionViewModel(
            await revisions.GetBoardAsync(userId),
            await revisions.GetHistoryAsync(userId, 30)));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Done(int id, RevisionOutcome outcome, string? returnUrl)
    {
        if (!Enum.IsDefined(outcome))
            return BadRequest();

        var result = await progress.ReviseAsync(User.GetUserId(), id, outcome);
        if (result is null)
            return NotFound();

        TempData["Message"] = outcome == RevisionOutcome.Recalled
            ? $"Revised. Next revision {result.NextRevision!.Value.Text()}."
            : $"Back to the first gap. Next revision {result.NextRevision!.Value.Text()}.";

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index");
    }
}
