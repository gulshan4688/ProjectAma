namespace ProjectAma.core.Entities;

public class UserSettings
{
    public required string UserId { get; set; }

    public Level Level { get; set; } = Level.Interview;

    // Day 1 of the 90-day plan.
    public DateOnly StartDate { get; set; }

    // Days to wait before each revision.
    public List<int> Intervals { get; set; } = [1, 3, 7, 14, 30];

    public int DailyQuestions { get; set; } = 4;

    public int WeeklyQuestions { get; set; } = 20;

    public int DailyRevisions { get; set; } = 5;

    public int WeeklyRevisions { get; set; } = 25;

    // Plan days the user marked as done.
    public List<int> DaysDone { get; set; } = [];
}
