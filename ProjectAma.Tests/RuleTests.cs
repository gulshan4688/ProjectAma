using ProjectAma.core.Entities;
using ProjectAma.core.Rules;
using ProjectAma.Infrastructure.Services;

namespace ProjectAma.Tests;

public class PlanScheduleTests
{
    // 5 January 2026 is a Monday.
    private static readonly DateOnly Monday = new(2026, 1, 5);

    [Fact]
    public void RolesFollowTheWeekday()
    {
        var plan = new PlanSchedule(Monday, Level.Interview);

        Assert.Equal(DayRole.Fundamentals, plan.RoleOf(1));
        Assert.Equal(DayRole.Solve, plan.RoleOf(2));
        Assert.Equal(DayRole.Solve, plan.RoleOf(6));
        Assert.Equal(DayRole.WeeklyRevision, plan.RoleOf(7));
        Assert.Equal(DayRole.FinalReview, plan.RoleOf(90));
    }

    [Theory]
    [InlineData(Level.Starter, 3)]
    [InlineData(Level.Interview, 4)]
    [InlineData(Level.Pro, 2)]
    public void EveryPlanFitsWhateverDayItStartsOn(Level level, int perDay)
    {
        for (var offset = 0; offset < 7; offset++)
        {
            var plan = new PlanSchedule(Monday.AddDays(offset), level);
            var days = Enumerable.Range(1, 63 * perDay).GroupBy(position => plan.DayFor(position, null)!.Value).ToList();

            Assert.Equal(63, days.Count);
            Assert.All(days, day =>
            {
                Assert.Equal(perDay, day.Count());
                Assert.Equal(DayRole.Solve, plan.RoleOf(day.Key));
            });
        }
    }

    [Fact]
    public void AMovedQuestionKeepsItsOwnDay()
    {
        var plan = new PlanSchedule(Monday, Level.Interview);

        Assert.Equal(40, plan.DayFor(1, 40));
        Assert.Equal(40, plan.DayFor(null, 40));
        Assert.Null(plan.DayFor(null, null));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(7, 1)]
    [InlineData(8, 2)]
    [InlineData(90, 13)]
    public void WeekOfDay(int day, int week) => Assert.Equal(week, PlanSchedule.WeekOf(day));
}

public class RevisionScheduleTests
{
    private static readonly int[] Intervals = [1, 3, 7];
    private static readonly DateOnly Today = new(2026, 1, 31);

    private static QuestionProgress New() => new() { UserId = "me" };

    [Fact]
    public void TheFirstTickPlansTheFirstRevision()
    {
        var progress = New();
        RevisionSchedule.SetStage(progress, Stages.Saw, true, Intervals, Today);

        Assert.Equal(new DateOnly(2026, 2, 1), progress.NextRevision);
        Assert.False(progress.IsSolved);
        Assert.Null(progress.SolvedOn);
    }

    [Theory]
    [InlineData(Stages.Saw, false)]
    [InlineData(Stages.Once, false)]
    [InlineData(Stages.Solo, true)]
    [InlineData(Stages.Glance, true)]
    [InlineData(Stages.Life, true)]
    public void SolvedMeansAnyOfTheLastThree(Stages stage, bool solved)
    {
        var progress = New();
        RevisionSchedule.SetStage(progress, stage, true, Intervals, Today);

        Assert.Equal(solved, progress.IsSolved);
    }

    [Fact]
    public void TickingAgainNeverMovesTheSolvedDate()
    {
        var progress = New();
        RevisionSchedule.SetStage(progress, Stages.Solo, true, Intervals, Today);
        RevisionSchedule.SetStage(progress, Stages.Solo, false, Intervals, Today.AddDays(1));
        RevisionSchedule.SetStage(progress, Stages.Solo, true, Intervals, Today.AddDays(2));

        Assert.Equal(Today, progress.SolvedOn);
    }

    [Fact]
    public void RecalledGrowsTheGapAndStopsAtTheLastOne()
    {
        var progress = New();
        var gaps = new List<int>();

        for (var i = 0; i < 4; i++)
        {
            RevisionSchedule.Revise(progress, RevisionOutcome.Recalled, Intervals, Today);
            gaps.Add(progress.NextRevision!.Value.DayNumber - Today.DayNumber);
        }

        Assert.Equal([3, 7, 7, 7], gaps);
    }

    [Fact]
    public void ForgotStartsAgain()
    {
        var progress = New();
        progress.RevisionStep = 2;
        RevisionSchedule.Revise(progress, RevisionOutcome.Forgot, Intervals, Today);

        Assert.Equal(0, progress.RevisionStep);
        Assert.Equal(Today.AddDays(1), progress.NextRevision);
    }
}

public class SmallRuleTests
{
    private static readonly DateOnly Today = new(2026, 3, 1);

    [Fact]
    public void StreakSurvivesAnEmptyToday()
    {
        var days = new HashSet<DateOnly> { Today.AddDays(-1), Today.AddDays(-2), Today.AddDays(-4) };

        Assert.Equal(2, Streak.Count(days, Today));

        days.Add(Today);
        Assert.Equal(3, Streak.Count(days, Today));
        Assert.Equal(0, Streak.Count(new HashSet<DateOnly>(), Today));
    }

    [Theory]
    [InlineData("https://leetcode.com/problems/two-sum", true)]
    [InlineData("http://example.com", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("/questions", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void OnlyWebLinksAreValid(string? url, bool valid) => Assert.Equal(valid, WebLink.IsValid(url));

    [Fact]
    public void IntervalsAreParsedOrRefused()
    {
        Assert.Equal([1, 3, 7], SettingsService.ParseIntervals("1, 3 7"));
        Assert.Null(SettingsService.ParseIntervals("1, x"));
        Assert.Null(SettingsService.ParseIntervals("0"));
        Assert.Null(SettingsService.ParseIntervals(""));
    }
}
