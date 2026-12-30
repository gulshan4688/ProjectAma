using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;
using ProjectAma.core.Interfaces;
using ProjectAma.core.Rules;
using ProjectAma.Infrastructure.Data;

namespace ProjectAma.Infrastructure.Services;

// Everything that changes a user's progress goes through here.
// Each method returns null (or false) when the question doesn't exist for this user.
public class ProgressService(AppDbContext db, SettingsService settingsService, IUserClock clock)
{
    public async Task<QuestionProgress?> SetStageAsync(string userId, int questionId, Stages stage, bool on)
    {
        var progress = await GetOrCreateAsync(userId, questionId);
        if (progress is null)
            return null;

        var settings = await settingsService.GetAsync(userId);
        RevisionSchedule.SetStage(progress, stage, on, settings.Intervals, clock.Today);

        if (on)
            await CountActivityAsync(userId);

        await db.SaveChangesAsync();
        return progress;
    }

    public async Task<QuestionProgress?> ReviseAsync(string userId, int questionId, RevisionOutcome outcome)
    {
        var progress = await GetOrCreateAsync(userId, questionId);
        if (progress is null)
            return null;

        var today = clock.Today;
        var settings = await settingsService.GetAsync(userId);
        RevisionSchedule.Revise(progress, outcome, settings.Intervals, today);

        // One history row per day: pressing the button again only changes the outcome.
        var entry = await db.Revisions.SingleOrDefaultAsync(r =>
            r.UserId == userId && r.QuestionId == questionId && r.RevisedOn == today);

        if (entry is null)
        {
            progress.RevisionCount++;
            db.Revisions.Add(new Revision
            {
                UserId = userId,
                QuestionId = questionId,
                RevisedOn = today,
                Outcome = outcome,
                Number = progress.RevisionCount
            });
        }
        else
        {
            entry.Outcome = outcome;
        }

        await CountActivityAsync(userId);
        await db.SaveChangesAsync();
        return progress;
    }

    // Used by the small edits: next date, notes, plan day, hidden.
    public async Task<bool> UpdateAsync(string userId, int questionId, Action<QuestionProgress> change)
    {
        var progress = await GetOrCreateAsync(userId, questionId);
        if (progress is null)
            return false;

        change(progress);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ToggleDayDoneAsync(string userId, int day)
    {
        if (day is < 1 or > PlanSchedule.TotalDays)
            return false;

        var settings = await settingsService.GetAsync(userId);

        // A new list, so EF Core sees the change.
        if (settings.DaysDone.Contains(day))
        {
            settings.DaysDone = settings.DaysDone.Where(d => d != day).ToList();
        }
        else
        {
            settings.DaysDone = [.. settings.DaysDone, day];
            await CountActivityAsync(userId);
        }

        await db.SaveChangesAsync();
        return true;
    }

    private async Task<QuestionProgress?> GetOrCreateAsync(string userId, int questionId)
    {
        var progress = await FindAsync(userId, questionId);
        if (progress is not null)
            return progress;

        if (!await db.Questions.OwnedOrShared(userId).AnyAsync(q => q.Id == questionId))
            return null;

        progress = new QuestionProgress { UserId = userId, QuestionId = questionId };
        db.Progress.Add(progress);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two quick clicks: the other request inserted the row first. Use that one.
            db.Entry(progress).State = EntityState.Detached;
            progress = await FindAsync(userId, questionId);
        }

        return progress;
    }

    private Task<QuestionProgress?> FindAsync(string userId, int questionId) =>
        db.Progress.SingleOrDefaultAsync(p => p.UserId == userId && p.QuestionId == questionId);

    private async Task CountActivityAsync(string userId)
    {
        var today = clock.Today;
        var activity = await db.Activity.FindAsync(userId, today);

        if (activity is null)
            db.Activity.Add(new DailyActivity { UserId = userId, Day = today, Count = 1 });
        else
            activity.Count++;
    }
}
