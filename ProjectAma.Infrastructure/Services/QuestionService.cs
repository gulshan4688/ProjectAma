using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;
using ProjectAma.core.Interfaces;
using ProjectAma.core.Rules;
using ProjectAma.Infrastructure.Data;

namespace ProjectAma.Infrastructure.Services;

// Filled by MVC from the query string: /Questions?search=tree&status=unsolved
public class QuestionFilter
{
    public string? Search { get; set; }
    public int? TopicId { get; set; }
    public Difficulty? Difficulty { get; set; }
    public ProblemList? List { get; set; }
    public string? Status { get; set; }     // new, attempted, solved, unsolved
    public string? Revision { get; set; }   // due, overdue, scheduled, none
    public string? Section { get; set; }    // plan, extended, own
    public int Page { get; set; } = 1;
}

public class QuestionService(AppDbContext db, SettingsService settingsService, IUserClock clock)
{
    public const int PageSize = 50;

    public async Task<PagedList<QuestionRow>> SearchAsync(string userId, QuestionFilter filter)
    {
        var today = clock.Today;
        var level = (await settingsService.GetAsync(userId)).Level;
        var query = db.Questions.AsNoTracking().OwnedOrShared(userId).NotHidden(userId);

        // Every word must match somewhere, so "tree amazon" finds Amazon's tree questions.
        foreach (var word in (filter.Search ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(6))
        {
            var isNumber = int.TryParse(word, out var number);

            query = query.Where(q => q.Title.Contains(word)
                || q.Topic.Name.Contains(word)
                || q.Companies.Any(c => c.Name.Contains(word))
                || q.Progress.Any(p => p.UserId == userId && p.Pattern.Contains(word))
                || (isNumber && q.SheetNumber == number));
        }

        if (filter.TopicId is { } topicId)
            query = query.Where(q => q.TopicId == topicId);

        if (filter.Difficulty is { } difficulty)
            query = query.Where(q => q.Difficulty == difficulty);

        if (filter.List is { } list && list != ProblemList.None)
            query = query.Where(q => (q.ProblemList & list) != 0);

        query = filter.Status switch
        {
            "new" => query.Where(q => !q.Progress.Any(p => p.UserId == userId && p.Stages != 0)),
            "attempted" => query.Where(q => q.Progress.Any(p => p.UserId == userId && p.Stages != 0)),
            "solved" => query.Where(q => q.Progress.Any(p => p.UserId == userId && (p.Stages & Stages.Solved) != 0)),
            "unsolved" => query.Where(q => !q.Progress.Any(p => p.UserId == userId && (p.Stages & Stages.Solved) != 0)),
            _ => query
        };

        query = filter.Revision switch
        {
            "due" => query.Where(q => q.Progress.Any(p => p.UserId == userId && p.NextRevision <= today)),
            "overdue" => query.Where(q => q.Progress.Any(p => p.UserId == userId && p.NextRevision < today)),
            "scheduled" => query.Where(q => q.Progress.Any(p => p.UserId == userId && p.NextRevision != null)),
            "none" => query.Where(q => !q.Progress.Any(p => p.UserId == userId && p.NextRevision != null)),
            _ => query
        };

        query = filter.Section switch
        {
            "plan" => query.Where(q => q.PlanItems.Any(i => i.Level == level)),
            "extended" => query.Where(q => q.OwnerId == null && !q.PlanItems.Any(i => i.Level == level)),
            "own" => query.Where(q => q.OwnerId == userId),
            _ => query
        };

        var total = await query.CountAsync();
        var pageCount = Math.Max(1, (total + PageSize - 1) / PageSize);
        var page = Math.Clamp(filter.Page, 1, pageCount);

        var questions = await query
            .WithProgress(userId, level)
            // The user's own plan first, in its order. Then everything else by topic.
            .OrderBy(q => !q.PlanItems.Any(i => i.Level == level))
            .ThenBy(q => q.PlanItems.Where(i => i.Level == level).Select(i => (int?)i.Position).FirstOrDefault())
            .ThenBy(q => q.Topic.DisplayOrder)
            .ThenBy(q => q.Topic.Name)
            .ThenBy(q => q.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new PagedList<QuestionRow>(await ToRowsAsync(userId, questions), total, page, PageSize);
    }

    public async Task<QuestionRow?> FindAsync(string userId, int id)
    {
        var level = (await settingsService.GetAsync(userId)).Level;

        var question = await db.Questions
            .AsNoTracking()
            .OwnedOrShared(userId)
            .WithProgress(userId, level)
            .Include(q => q.Practice)
            .Include(q => q.Companies.OrderBy(c => c.Name))
            .AsSplitQuery()
            .SingleOrDefaultAsync(q => q.Id == id);

        return question is null ? null : (await ToRowsAsync(userId, [question]))[0];
    }

    public Task<List<Revision>> GetRevisionsAsync(string userId, int questionId) =>
        db.Revisions
            .AsNoTracking()
            .Where(r => r.UserId == userId && r.QuestionId == questionId)
            .OrderByDescending(r => r.RevisedOn)
            .ToListAsync();

    // The shared bank with one company's questions.
    public async Task<List<QuestionRow>> GetForCompanyAsync(string userId, int companyId)
    {
        var level = (await settingsService.GetAsync(userId)).Level;

        var questions = await db.Questions
            .AsNoTracking()
            .OwnedOrShared(userId)
            .NotHidden(userId)
            .Where(q => q.Companies.Any(c => c.Id == companyId))
            .WithProgress(userId, level)
            .OrderBy(q => q.Topic.DisplayOrder)
            .ThenBy(q => q.Title)
            .ToListAsync();

        return await ToRowsAsync(userId, questions);
    }

    // Built-in topics first, then the user's own.
    public Task<List<Topic>> GetTopicsAsync(string userId) =>
        db.Topics
            .AsNoTracking()
            .Where(t => t.OwnerId == null || t.OwnerId == userId)
            .OrderBy(t => t.OwnerId != null)
            .ThenBy(t => t.DisplayOrder)
            .ThenBy(t => t.Name)
            .ToListAsync();

    // Creates (id null) or edits the user's own question. Returns the id, or null when not allowed.
    public async Task<int?> SaveOwnAsync(string userId, int? id, string title, string? url,
                                         int topicId, Difficulty difficulty)
    {
        if (!await db.Topics.AnyAsync(t => t.Id == topicId && (t.OwnerId == null || t.OwnerId == userId)))
            return null;

        Question? question;

        if (id is null)
        {
            question = new Question
            {
                Title = title,
                Url = "",
                ExternalId = NewExternalId(),
                OwnerId = userId
            };
            db.Questions.Add(question);
        }
        else
        {
            question = await db.Questions.SingleOrDefaultAsync(q => q.Id == id && q.OwnerId == userId);
            if (question is null)
                return null;
        }

        question.Title = title;
        question.Url = WebLink.IsValid(url) ? url! : "";
        question.TopicId = topicId;
        question.Difficulty = difficulty;

        await db.SaveChangesAsync();
        return question.Id;
    }

    // Only the user's own questions. Shared ones can be hidden, never deleted.
    public async Task<bool> DeleteOwnAsync(string userId, int id) =>
        await db.Questions.Where(q => q.Id == id && q.OwnerId == userId).ExecuteDeleteAsync() > 0;

    public static string NewExternalId() => $"own-{Guid.NewGuid():N}";

    private async Task<List<QuestionRow>> ToRowsAsync(string userId, List<Question> questions)
    {
        var settings = await settingsService.GetAsync(userId);
        var schedule = new PlanSchedule(settings.StartDate, settings.Level);

        return questions.Select(q =>
        {
            var progress = q.ProgressOrEmpty(userId);
            return new QuestionRow(q, progress, schedule.DayFor(q.PlanPosition(), progress.PlanDay));
        }).ToList();
    }
}
