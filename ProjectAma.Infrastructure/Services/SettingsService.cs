using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;
using ProjectAma.core.Interfaces;
using ProjectAma.core.Rules;
using ProjectAma.Infrastructure.Data;

namespace ProjectAma.Infrastructure.Services;

public class SettingsService(AppDbContext db, IUserClock clock)
{
    // The first visit creates the row, so Day 1 is the day the user first signs in.
    public async Task<UserSettings> GetAsync(string userId, Level firstLevel = Level.Interview)
    {
        var settings = await db.Settings.FindAsync(userId);
        if (settings is not null)
            return settings;

        settings = new UserSettings { UserId = userId, StartDate = clock.Today };
        SetLevel(settings, firstLevel);
        db.Settings.Add(settings);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two requests arrived together and the other one created it first.
            db.Entry(settings).State = EntityState.Detached;
            settings = await db.Settings.SingleAsync(s => s.UserId == userId);
        }

        return settings;
    }

    // A new level brings its own pace, so the question targets change with it.
    public static void SetLevel(UserSettings settings, Level level)
    {
        settings.Level = level;
        settings.DailyQuestions = PlanSchedule.QuestionsPerDay(level);
        settings.WeeklyQuestions = settings.DailyQuestions * 5;
    }

    public async Task SaveAsync(UserSettings settings)
    {
        db.Update(settings);
        await db.SaveChangesAsync();
    }

    // "1, 3, 7" -> [1, 3, 7]. Returns null when the text is not a valid list.
    public static List<int>? ParseIntervals(string? text)
    {
        var parts = (text ?? "").Split([',', ' '], StringSplitOptions.RemoveEmptyEntries);
        var days = new List<int>();

        foreach (var part in parts)
        {
            if (!int.TryParse(part, out var day) || day is < 1 or > 365)
                return null;

            days.Add(day);
        }

        return days.Count is 0 or > 12 ? null : days;
    }
}
