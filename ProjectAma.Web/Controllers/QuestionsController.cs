using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectAma.core.Interfaces;
using ProjectAma.core.Rules;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Models;
using ProjectAma.Web.Services;

namespace ProjectAma.Web.Controllers;

[Authorize]
public class QuestionsController(QuestionService questions, ProgressService progress, IAiCoach ai) : Controller
{
    public async Task<IActionResult> Index(QuestionFilter filter)
    {
        var userId = User.GetUserId();

        return View(new QuestionListViewModel
        {
            Filter = filter,
            Result = await questions.SearchAsync(userId, filter),
            Topics = await questions.GetTopicsAsync(userId)
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = User.GetUserId();
        var row = await questions.FindAsync(userId, id);

        if (row is null)
            return NotFound();

        return View(new QuestionDetailsViewModel
        {
            Row = row,
            Revisions = await questions.GetRevisionsAsync(userId, id),
            AiEnabled = ai.IsEnabled
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Notes(int id, QuestionNotesForm form)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        return await UpdateAndReturn(id, "Notes saved.", p =>
        {
            p.Pattern = form.Pattern?.Trim() ?? "";
            p.Notes = form.Notes ?? "";
        });
    }

    // An empty date removes the question from revision.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> NextRevision(int id, DateOnly? date) =>
        UpdateAndReturn(id, "Next revision saved.", p => p.NextRevision = date);

    // An empty day puts the question back on its normal day.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, int? day)
    {
        if (day is < 1 or > PlanSchedule.TotalDays)
            return BadRequest();

        return await UpdateAndReturn(id, "Plan day saved.", p => p.PlanDay = day);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Hide(int id, bool hidden)
    {
        if (!await progress.UpdateAsync(User.GetUserId(), id, p => p.IsHidden = hidden))
            return NotFound();

        TempData["Message"] = hidden ? "Question hidden. You can bring it back in Settings." : "Question is back.";
        return hidden ? RedirectToAction("Index") : RedirectToAction("Index", "Settings");
    }

    [HttpGet]
    public async Task<IActionResult> Add()
    {
        return View("Edit", new QuestionFormViewModel { Topics = await questions.GetTopicsAsync(User.GetUserId()) });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = User.GetUserId();
        var question = (await questions.FindAsync(userId, id))?.Question;

        // Only the user's own questions can be edited.
        if (question is null || question.OwnerId != userId)
            return NotFound();

        return View(new QuestionFormViewModel
        {
            Id = question.Id,
            Title = question.Title,
            Link = question.Url,
            TopicId = question.TopicId,
            Difficulty = question.Difficulty,
            Topics = await questions.GetTopicsAsync(userId)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(QuestionFormViewModel model)
    {
        var userId = User.GetUserId();

        if (!string.IsNullOrEmpty(model.Link) && !WebLink.IsValid(model.Link))
            ModelState.AddModelError(nameof(model.Link), "The link must start with http:// or https://.");

        if (!ModelState.IsValid)
        {
            model.Topics = await questions.GetTopicsAsync(userId);
            return View("Edit", model);
        }

        var id = await questions.SaveOwnAsync(userId, model.Id, model.Title.Trim(), model.Link,
                                              model.TopicId, model.Difficulty);
        if (id is null)
            return NotFound();

        TempData["Message"] = "Question saved.";
        return RedirectToAction("Details", new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await questions.DeleteOwnAsync(User.GetUserId(), id))
            return NotFound();

        TempData["Message"] = "Question deleted.";
        return RedirectToAction("Index");
    }

    private async Task<IActionResult> UpdateAndReturn(int id, string message,
                                                      Action<core.Entities.QuestionProgress> change)
    {
        if (!await progress.UpdateAsync(User.GetUserId(), id, change))
            return NotFound();

        TempData["Message"] = message;
        return RedirectToAction("Details", new { id });
    }
}
