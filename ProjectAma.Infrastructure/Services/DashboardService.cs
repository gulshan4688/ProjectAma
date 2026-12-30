using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;
using ProjectAma.core.Interfaces;
using ProjectAma.core.Rules;
using ProjectAma.Infrastructure.Data;

namespace ProjectAma.Infrastructure.Services;

public class DashboardService(AppDbContext db, SettingsService settingsService, PlanService planService,
                              RevisionService revisionService, IUserClock clock)
{
    public async Task<Dashboard> GetAsync(string userId)
    {
        var today = clock.Today;
        var settings = await settingsService.GetAsync(userId);
        var schedule = new PlanSchedule(settings.StartDate, settings.Level);
        var currentDay = schedule.CurrentDay(today);

        var rows = await planService.GetRowsAsync(userId, settings.Level, schedule);
        var planned = rows.Where(r => r.Question.PlanPosition() != null).ToList();

        // Monday to Sunday.
        var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var weekEnd = weekStart.AddDays(6);

        var activeDays = await db.Activity
            .Where(a => a.UserId == userId && a.Count > 0)
            .Select(a => a.Day)
            .ToListAsync();

        var topics = planned
            .GroupBy(r => r.Question.Topic.Name)
            .OrderBy(g => g.Min(r => r.Question.PlanPosition()))
            .Select(g => new TopicProgress(g.Key, g.Count(r => r.Progress.IsSolved), g.Count()))
            .ToList();

        var mastery = StageLabels.All
            .Select(s => new TopicProgress(s.Name, planned.Count(r => r.Progress.Stages.HasFlag(s.Stage)), planned.Count))
            .ToList();

        // Before Day 1 show the first day. After Day 90 there is nothing left to show.
        var shownDay = Math.Max(currentDay, 1);
        var planToday = shownDay > PlanSchedule.TotalDays
            ? null
            : new PlanDay(shownDay, schedule.DateOf(shownDay), schedule.RoleOf(shownDay), shownDay == currentDay,
                          settings.DaysDone.Contains(shownDay), rows.Where(r => r.PlanDay == shownDay).ToList());

        return new Dashboard(
            Level: settings.Level,
            PlanSolved: planned.Count(r => r.Progress.IsSolved),
            PlanTotal: planned.Count,
            Expected: planned.Count(r => r.PlanDay < currentDay), // today is not late yet
            CurrentDay: currentDay,
            RevisionsDue: await revisionService.CountDueAsync(userId),
            Streak: Streak.Count(activeDays.ToHashSet(), today),
            Today:
            [
                new Target("Questions solved", await SolvedBetweenAsync(userId, today, today), settings.DailyQuestions),
                new Target("Revisions done", await RevisedBetweenAsync(userId, today, today), settings.DailyRevisions)
            ],
            Week:
            [
                new Target("Questions solved", await SolvedBetweenAsync(userId, weekStart, weekEnd), settings.WeeklyQuestions),
                new Target("Revisions done", await RevisedBetweenAsync(userId, weekStart, weekEnd), settings.WeeklyRevisions)
            ],
            PlanToday: planToday,
            Topics: topics,
            Mastery: mastery);
    }

    private Task<int> SolvedBetweenAsync(string userId, DateOnly from, DateOnly to) =>
        db.Progress.CountAsync(p => p.UserId == userId
            && (p.Stages & Stages.Solved) != 0
            && p.SolvedOn >= from && p.SolvedOn <= to);

    private Task<int> RevisedBetweenAsync(string userId, DateOnly from, DateOnly to) =>
        db.Revisions.CountAsync(r => r.UserId == userId && r.RevisedOn >= from && r.RevisedOn <= to);
}
