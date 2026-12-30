using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectAma.core.Entities;
using ProjectAma.core.Interfaces;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Services;

namespace ProjectAma.Web.Controllers;

// Called by site.js when a box is ticked. It answers with JSON, so the page doesn't reload.
[Authorize]
public class ProgressController(ProgressService progress, TopicBankService topicBank, IUserClock clock) : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Stage(int id, Stages stage, bool on)
    {
        if (!StageLabels.All.Any(s => s.Stage == stage))
            return BadRequest();

        var result = await progress.SetStageAsync(User.GetUserId(), id, stage, on);
        if (result is null)
            return NotFound();

        var (text, css) = result.NextRevisionText(clock.Today);
        return Json(new { solved = result.IsSolved, next = text, nextClass = css });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TopicStage(int id, TopicStages stage, bool on)
    {
        if (!StageLabels.Topic.Any(s => s.Stage == stage))
            return BadRequest();

        var saved = await topicBank.UpdateMarkAsync(User.GetUserId(), id,
            mark => mark.Stages = on ? mark.Stages | stage : mark.Stages & ~stage);

        return saved ? Json(new { }) : NotFound();
    }
}
