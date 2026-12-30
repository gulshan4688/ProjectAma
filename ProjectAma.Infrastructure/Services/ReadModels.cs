using ProjectAma.core.Entities;
using ProjectAma.core.Rules;

namespace ProjectAma.Infrastructure.Services;

// What the services hand to the pages. Records, because the pages only read them.

// Progress is never null here: an untouched question gets an empty one.
public record QuestionRow(Question Question, QuestionProgress Progress, int? PlanDay);

public record PagedList<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public int PageCount => Math.Max(1, (Total + PageSize - 1) / PageSize);
}

public record TopicProgress(string Topic, int Solved, int Total);

public record RevisionBoard(
    IReadOnlyList<QuestionRow> Overdue,
    IReadOnlyList<QuestionRow> DueToday,
    IReadOnlyList<Revision> DoneToday,
    IReadOnlyList<QuestionRow> Upcoming)
{
    public int Remaining => Overdue.Count + DueToday.Count;
}

public record PlanDay(int Day, DateOnly Date, DayRole Role, bool IsToday, bool IsDone,
                      IReadOnlyList<QuestionRow> Questions);

public record PlanWeek(Level Level, int Week, DateOnly From, DateOnly To, int CurrentDay,
                       IReadOnlyList<PlanDay> Days, IReadOnlyList<string> Topics,
                       IReadOnlyList<WeekSummary> AllWeeks);

// One stretch of the roadmap: "Days 2 to 9, Arrays, 21 questions".
public record RoadmapStop(string Topic, int FirstDay, int LastDay, int Count);

public record LevelPreview(Level Level, int PerDay, int Total, IReadOnlyList<RoadmapStop> Stops,
                           IReadOnlyList<Question> FirstDay);

public record WeekSummary(int Week, int Solved, int Total);

public record Target(string Label, int Done, int Goal)
{
    public int Percent => Goal == 0 ? 0 : Math.Min(100, Done * 100 / Goal);
}

public record Dashboard(
    Level Level,
    int PlanSolved,
    int PlanTotal,
    int Expected,
    int CurrentDay,
    int RevisionsDue,
    int Streak,
    IReadOnlyList<Target> Today,
    IReadOnlyList<Target> Week,
    PlanDay? PlanToday,
    IReadOnlyList<TopicProgress> Topics,
    IReadOnlyList<TopicProgress> Mastery);
