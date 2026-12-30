using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Services;

namespace ProjectAma.Web.Controllers;

[Authorize]
public class TopicsController(TopicBankService topics) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(await topics.GetTopicsAsync(User.GetUserId()));
    }

    public async Task<IActionResult> Details(int id)
    {
        var page = await topics.GetTopicAsync(User.GetUserId(), id);
        return page is null ? NotFound() : View(page);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add([Required, StringLength(50)] string name)
    {
        if (!ModelState.IsValid || name.Trim() == "")
            TempData["Error"] = "Give the topic a name of up to 50 characters.";
        else if (await topics.AddTopicAsync(User.GetUserId(), name.Trim()))
            TempData["Message"] = "Topic added.";
        else
            TempData["Error"] = "You already have a topic with that name.";

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (await topics.DeleteTopicAsync(User.GetUserId(), id))
            TempData["Message"] = "Topic deleted.";
        else
            TempData["Error"] = "Only your own topics can be deleted, and only when they are empty.";

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Notes(int id, int topicId, [StringLength(20000)] string? notes)
    {
        if (!ModelState.IsValid)
            return BadRequest();

        if (!await topics.UpdateMarkAsync(User.GetUserId(), id, m => m.Notes = notes ?? ""))
            return NotFound();

        TempData["Message"] = "Notes saved.";
        return RedirectToAction("Details", null, new { id = topicId }, $"q-{id}");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Hide(int id, int topicId, bool hidden)
    {
        if (!await topics.UpdateMarkAsync(User.GetUserId(), id, m => m.IsHidden = hidden))
            return NotFound();

        TempData["Message"] = hidden ? "Question removed. You can restore it at the bottom of the page." : "Question restored.";
        return RedirectToAction("Details", new { id = topicId });
    }
}
