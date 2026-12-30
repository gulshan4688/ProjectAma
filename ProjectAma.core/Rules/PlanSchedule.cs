using ProjectAma.core.Entities;

namespace ProjectAma.core.Rules;

public enum DayRole
{
    Fundamentals,   // Monday
    Solve,          // Tuesday to Saturday
    WeeklyRevision, // Sunday
    FinalReview     // Day 90
}

// Turns a start date into the 90-day calendar. Pure C#: no database, so it is easy to test.
public class PlanSchedule
{
    public const int TotalDays = 90;
    public const int TotalWeeks = (TotalDays + 6) / 7;

    private readonly List<int> _solveDays;
    private readonly int _perDay;

    public PlanSchedule(DateOnly startDate, Level level)
    {
        StartDate = startDate;
        _perDay = QuestionsPerDay(level);
        _solveDays = Enumerable.Range(1, TotalDays).Where(d => RoleOf(d) == DayRole.Solve).ToList();
    }

    public DateOnly StartDate { get; }

    // Starter questions are short, pro questions can take an hour.
    public static int QuestionsPerDay(Level level) => level switch
    {
        Level.Starter => 3,
        Level.Pro => 2,
        _ => 4
    };

    public DateOnly DateOf(int day) => StartDate.AddDays(day - 1);

    // Can be below 1 (plan not started) or above 90 (plan finished).
    public int CurrentDay(DateOnly today) => today.DayNumber - StartDate.DayNumber + 1;

    public static int WeekOf(int day) => (day + 6) / 7;

    public static (int First, int Last) DaysOfWeek(int week) =>
        ((week - 1) * 7 + 1, Math.Min(week * 7, TotalDays));

    public DayRole RoleOf(int day)
    {
        if (day == TotalDays)
            return DayRole.FinalReview;

        return DateOf(day).DayOfWeek switch
        {
            DayOfWeek.Monday => DayRole.Fundamentals,
            DayOfWeek.Sunday => DayRole.WeeklyRevision,
            _ => DayRole.Solve
        };
    }

    // The level decides how many questions a solve day has. A question the user moved keeps its own day.
    public int? DayFor(int? position, int? movedTo)
    {
        if (movedTo is not null)
            return movedTo;

        if (position is null)
            return null;

        var index = (position.Value - 1) / _perDay;
        return _solveDays[Math.Min(index, _solveDays.Count - 1)];
    }
}
