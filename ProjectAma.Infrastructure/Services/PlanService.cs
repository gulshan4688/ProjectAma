using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;
using ProjectAma.core.Interfaces;
using ProjectAma.core.Rules;
using ProjectAma.Infrastructure.Data;

namespace ProjectAma.Infrastructure.Services;

public class PlanService(AppDbContext db, SettingsService settingsService, IUserClock clock)
{
    // Every question in the user's plan, with the day it falls on.
    public async Task<List<QuestionRow>> GetRowsAsync(string userId, Level level, PlanSchedule schedule)
    {
        var questions = await db.Questions
            .AsNoTracking()
            .OwnedOrShared(userId)
            .NotHidden(userId)
            .Where(q => q.PlanItems.Any(i => i.Level == level)
                     || q.Progress.Any(p => p.UserId == userId && p.PlanDay != null))
            .WithProgress(userId, level)
            .Include(q => q.Practice)
            .AsSplitQuery()
            .ToListAsync();

        return questions.OrderBy(q => q.PlanPosition() ?? int.MaxValue).Select(q =>
        {
            var progress = q.ProgressOrEmpty(userId);
            return new QuestionRow(q, progress, schedule.DayFor(q.PlanPosition(), progress.PlanDay));
        }).ToList();
    }

    // What a visitor sees before registering: the road of one level, as if it started today.
    public async Task<LevelPreview> GetPreviewAsync(Level level)
    {
        var items = await db.PlanItems
            .AsNoTracking()
            .Include(i => i.Question).ThenInclude(q => q.Topic)
            .Include(i => i.Question).ThenInclude(q => q.Practice)
            .Where(i => i.Level == level)
            .OrderBy(i => i.Position)
            .ToListAsync();

        var schedule = new PlanSchedule(clock.Today, level);
        var stops = new List<RoadmapStop>();

        foreach (var item in items)
        {
            var day = schedule.DayFor(item.Position, null)!.Value;
            var topic = item.Question.Topic.Name;

            // The same topic again: make the last stop longer. A new topic: start a new stop.
            if (stops.Count > 0 && stops[^1].Topic == topic)
                stops[^1] = stops[^1] with { LastDay = day, Count = stops[^1].Count + 1 };
            else
                stops.Add(new RoadmapStop(topic, day, day, 1));
        }

        var perDay = PlanSchedule.QuestionsPerDay(level);
        return new LevelPreview(level, perDay, items.Count, stops, items.Take(perDay).Select(i => i.Question).ToList());
    }

    public async Task<PlanWeek> GetWeekAsync(string userId, int? week)
    {
        var settings = await settingsService.GetAsync(userId);
        var schedule = new PlanSchedule(settings.StartDate, settings.Level);
        var currentDay = schedule.CurrentDay(clock.Today);

        // No week asked for: open the one the user is in.
        var number = Math.Clamp(week ?? PlanSchedule.WeekOf(Math.Max(currentDay, 1)), 1, PlanSchedule.TotalWeeks);
        var (first, last) = PlanSchedule.DaysOfWeek(number);

        var rows = await GetRowsAsync(userId, settings.Level, schedule);
        var byDay = rows.ToLookup(r => r.PlanDay!.Value);

        var days = Enumerable.Range(first, last - first + 1)
            .Select(d => new PlanDay(d, schedule.DateOf(d), schedule.RoleOf(d), d == currentDay,
                                     settings.DaysDone.Contains(d), byDay[d].ToList()))
            .ToList();

        var topics = days.SelectMany(d => d.Questions)
            .Select(r => r.Question.Topic)
            .DistinctBy(t => t.Id)
            .Select(t => t.Name)
            .ToList();

        var weeks = Enumerable.Range(1, PlanSchedule.TotalWeeks)
            .Select(w =>
            {
                var inWeek = rows.Where(r => PlanSchedule.WeekOf(r.PlanDay!.Value) == w).ToList();
                return new WeekSummary(w, inWeek.Count(r => r.Progress.IsSolved), inWeek.Count);
            })
            .ToList();

        return new PlanWeek(settings.Level, number, schedule.DateOf(first), schedule.DateOf(last), currentDay, days, topics, weeks);
    }
}
