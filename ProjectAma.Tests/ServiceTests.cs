using System.Text;
using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Services;

namespace ProjectAma.Tests;

public class ServiceTests
{
    // 758 from the first bank, 82 starter questions and 76 pro questions.
    private const int Bank = 916;

    [Fact]
    public async Task EveryLevelHasItsOwnPlan()
    {
        await using var test = await TestDatabase.CreateAsync("ann");
        await using var db = test.Open();

        foreach (var (level, total, first) in new[]
        {
            (Level.Starter, 189, "Greet by Name"),
            (Level.Interview, 252, "Largest Element in an Array"),
            (Level.Pro, 126, "First Missing Positive")
        })
        {
            var preview = await test.Plan(db).GetPreviewAsync(level);
            Assert.Equal(total, preview.Total);
            Assert.Equal(total, preview.Stops.Sum(s => s.Count));
            Assert.Equal(first, preview.FirstDay[0].Title);
        }
    }

    [Fact]
    public async Task ChangingTheLevelKeepsTheTicks()
    {
        await using var test = await TestDatabase.CreateAsync("ann");
        var id = await IdOf(test, "a2z-39"); // in the starter plan and in the interview plan

        await using (var db = test.Open())
        {
            await test.Settings(db).GetAsync("ann", Level.Starter);
            await test.Progress(db).SetStageAsync("ann", id, Stages.Solo, true);
        }

        await using (var db = test.Open())
        {
            var settings = await test.Settings(db).GetAsync("ann");
            Assert.Equal((3, 15), (settings.DailyQuestions, settings.WeeklyQuestions));
            Assert.Equal((1, 189), await Solved(db));

            SettingsService.SetLevel(settings, Level.Interview);
            await test.Settings(db).SaveAsync(settings);
        }

        await using (var db = test.Open())
            Assert.Equal((1, 252), await Solved(db));

        async Task<(int, int)> Solved(Infrastructure.Data.AppDbContext db)
        {
            var dashboard = await test.Dashboard(db).GetAsync("ann");
            return (dashboard.PlanSolved, dashboard.PlanTotal);
        }
    }

    [Fact]
    public async Task StarterQuestionsHaveTextAndCodeInBothLanguages()
    {
        await using var test = await TestDatabase.CreateAsync();
        await using var db = test.Open();
        var texts = await db.PracticeProblems.ToListAsync();

        Assert.Equal(82, texts.Count);
        Assert.All(texts, t =>
        {
            Assert.NotEmpty(t.Examples);
            Assert.Contains("int main()", t.Cpp);
            Assert.Contains("public class Main", t.Java);
            Assert.Contains("Write your code here", t.Cpp);
            Assert.Contains("Write your code here", t.Java);
        });
    }

    [Fact]
    public async Task SeedingAgainChangesNothingAndRepairsThePlan()
    {
        await using var test = await TestDatabase.CreateAsync();

        await using (var db = test.Open())
            await db.PlanItems.Where(i => i.Level == Level.Pro && i.Position > 100).ExecuteDeleteAsync();

        await using (var db = test.Open())
            await Infrastructure.Data.Seed.DbSeeder.SeedAsync(db);

        await using var check = test.Open();
        Assert.Equal(Bank, await check.Questions.CountAsync());
        Assert.Equal(126, await check.PlanItems.CountAsync(i => i.Level == Level.Pro));
    }

    private static async Task<int> IdOf(TestDatabase test, string externalId)
    {
        await using var db = test.Open();
        return await db.Questions.Where(q => q.ExternalId == externalId).Select(q => q.Id).SingleAsync();
    }

    [Fact]
    public async Task DashboardCountsSolvedQuestionsAndDueRevisions()
    {
        await using var test = await TestDatabase.CreateAsync("ann");
        var id = await IdOf(test, "a2z-39"); // question 1 of the interview plan

        await using (var db = test.Open())
            await test.Progress(db).SetStageAsync("ann", id, Stages.Solo, true);

        await using (var db = test.Open())
        {
            var today = await test.Dashboard(db).GetAsync("ann");
            Assert.Equal(1, today.PlanSolved);
            Assert.Equal(252, today.PlanTotal);
            Assert.Equal(1, today.CurrentDay);
            Assert.Equal(0, today.RevisionsDue);
            Assert.Equal(1, today.Streak);
            Assert.Equal(1, today.Today[0].Done);
            Assert.Equal(4, today.PlanToday!.Questions.Count);
        }

        test.Clock.Today = test.Clock.Today.AddDays(1);

        await using (var db = test.Open())
            Assert.Equal(1, (await test.Dashboard(db).GetAsync("ann")).RevisionsDue);
    }

    [Fact]
    public async Task RevisingTwiceOnOneDayKeepsOneHistoryRow()
    {
        await using var test = await TestDatabase.CreateAsync("ann");
        var id = await IdOf(test, "a2z-35");

        await using (var db = test.Open())
            await test.Progress(db).ReviseAsync("ann", id, RevisionOutcome.Recalled);
        await using (var db = test.Open())
            await test.Progress(db).ReviseAsync("ann", id, RevisionOutcome.Forgot);

        await using var check = test.Open();
        var revision = await check.Revisions.SingleAsync();
        Assert.Equal(RevisionOutcome.Forgot, revision.Outcome);
        Assert.Equal(1, (await check.Progress.SingleAsync()).RevisionCount);
    }

    [Fact]
    public async Task OneUserNeverSeesAnotherUsersData()
    {
        await using var test = await TestDatabase.CreateAsync("ann", "bob");
        int own;

        await using (var db = test.Open())
        {
            var topicId = await db.Topics.Select(t => t.Id).FirstAsync();
            own = (await test.Questions(db).SaveOwnAsync("ann", null, "Ann's question", null, topicId, Difficulty.Easy))!.Value;
        }

        var shared = await IdOf(test, "a2z-35");
        await using (var db = test.Open())
            await test.Progress(db).UpdateAsync("ann", shared, p => p.Notes = "private");

        await using (var db = test.Open())
        {
            var questions = test.Questions(db);
            Assert.NotNull(await questions.FindAsync("ann", own));
            Assert.Null(await questions.FindAsync("bob", own));
            Assert.Equal("", (await questions.FindAsync("bob", shared))!.Progress.Notes);
            Assert.False(await questions.DeleteOwnAsync("bob", own));
            Assert.False(await questions.DeleteOwnAsync("ann", shared));
            Assert.Null(await test.Progress(db).SetStageAsync("bob", own, Stages.Saw, true));
            Assert.Equal(Bank, (await questions.SearchAsync("bob", new QuestionFilter())).Total);
            Assert.Equal(Bank + 1, (await questions.SearchAsync("ann", new QuestionFilter())).Total);
        }
    }

    [Fact]
    public async Task FiltersWorkTogether()
    {
        await using var test = await TestDatabase.CreateAsync("ann");
        var id = await IdOf(test, "a2z-35");

        await using (var db = test.Open())
            await test.Progress(db).SetStageAsync("ann", id, Stages.Solo, true);

        await using var check = test.Open();
        var questions = test.Questions(check);

        Assert.Equal(1, (await questions.SearchAsync("ann", new QuestionFilter { Status = "solved" })).Total);
        Assert.Equal(Bank - 1, (await questions.SearchAsync("ann", new QuestionFilter { Status = "unsolved" })).Total);
        Assert.Equal(252, (await questions.SearchAsync("ann", new QuestionFilter { Section = "plan" })).Total);
        Assert.Equal(1, (await questions.SearchAsync("ann", new QuestionFilter { Search = "Merge Sort", Status = "solved", Section = "plan" })).Total);
        Assert.Equal(0, (await questions.SearchAsync("ann", new QuestionFilter { Status = "solved", Revision = "none" })).Total);

        var last = await questions.SearchAsync("ann", new QuestionFilter { Page = 999 });
        Assert.Equal(last.PageCount, last.Page);
        Assert.NotEmpty(last.Items);
    }

    private const string OldExport = """
        {
          "app": "dsa-mastery", "version": 3,
          "settings": { "theme": "dark", "scope": "core", "startDate": "2025-12-01", "intervals": [2, 4], "daysDone": [1, 2, 200], "customTopics": ["Hashing"] },
          "targets": { "daily_questions": 6, "weekly_questions": 30, "daily_revisions": 7, "weekly_revisions": 35 },
          "questions": [
            { "key": "a2z-35", "builtin_id": "a2z-35", "title": null, "url": null, "topic": null, "difficulty": null, "pattern": "divide", "notes": "my note", "date_added": null, "hidden": false, "stages": [true, true, true, false, false], "solved_on": "2025-12-02", "rev_step": 1, "next_revision": "2026-01-05", "plan_day": 12 },
            { "key": "9f2c", "builtin_id": null, "title": "My own one", "url": "javascript:alert(1)", "topic": "Linked List", "difficulty": "H", "pattern": "", "notes": "", "date_added": "2025-12-03", "hidden": false, "stages": [true, false, false, false, false], "solved_on": null, "rev_step": 0, "next_revision": null, "plan_day": null },
            { "key": "gone-1", "builtin_id": "gone-1", "stages": null }
          ],
          "history": [
            { "key": "a2z-35", "revised_on": "2025-12-05", "outcome": "forgot", "revision_number": 2 },
            { "key": "a2z-35", "revised_on": "2025-12-03", "outcome": "recalled", "revision_number": 1 }
          ],
          "activity": { "2025-12-02": 5, "bad": 3 }
        }
        """;

    private static async Task<ImportResult> Import(TestDatabase test, string user, string json)
    {
        await using var db = test.Open();
        return await test.Backup(db).ImportAsync(user, new MemoryStream(Encoding.UTF8.GetBytes(json)));
    }

    [Fact]
    public async Task ImportsTheOldExportAndCanBeRepeated()
    {
        await using var test = await TestDatabase.CreateAsync("ann");

        var first = await Import(test, "ann", OldExport);
        var second = await Import(test, "ann", OldExport);

        Assert.True(first.Succeeded);
        Assert.Equal((2, 1, 2), (first.Questions, first.OwnQuestions, first.Revisions));
        Assert.Single(first.Notes); // gone-1 is not in the bank
        Assert.Equal((2, 0, 0), (second.Questions, second.OwnQuestions, second.Revisions));

        await using var db = test.Open();
        var progress = await db.Progress.Include(p => p.Question).SingleAsync(p => p.Question.ExternalId == "a2z-35");
        Assert.Equal(Stages.Saw | Stages.Once | Stages.Solo, progress.Stages);
        Assert.Equal(new DateOnly(2025, 12, 2), progress.SolvedOn);
        Assert.Equal(new DateOnly(2026, 1, 5), progress.NextRevision);
        Assert.Equal((1, 2, 12, "my note", "divide"),
            (progress.RevisionStep, progress.RevisionCount, progress.PlanDay, progress.Notes, progress.Pattern));

        var history = await db.Revisions.OrderBy(r => r.RevisedOn).ToListAsync();
        Assert.Equal([1, 2], history.Select(r => r.Number));
        Assert.Equal(RevisionOutcome.Forgot, history[1].Outcome);

        var own = await db.Questions.Include(q => q.Topic).SingleAsync(q => q.OwnerId == "ann");
        Assert.Equal(("My own one", "", "LinkedList", Difficulty.Hard),
            (own.Title, own.Url, own.Topic.Name, own.Difficulty));

        var settings = await db.Settings.SingleAsync();
        Assert.Equal(new DateOnly(2025, 12, 1), settings.StartDate);
        Assert.Equal([2, 4], settings.Intervals);
        Assert.Equal([1, 2], settings.DaysDone);
        Assert.Equal(6, settings.DailyQuestions);
        Assert.Equal(5, (await db.Activity.SingleAsync()).Count);
        Assert.Equal("Hashing", (await db.Topics.SingleAsync(t => t.OwnerId == "ann")).Name);
    }

    [Fact]
    public async Task ImportsTheTopicBank()
    {
        await using var test = await TestDatabase.CreateAsync("ann");
        const string bank = """
            {"v":2,
             "marks":{"a2z-35":{"s":[1,0,1],"t":1},"tb-1":{"s":[0,1,0],"t":1},"nope":{"s":[1,1,1],"t":1}},
             "added":{"tb-1":{"title":"Cyclic sort","url":"","plat":"lc","d":"M","topic":"Arrays","c":1,"t":1}},
             "notes":{"a2z-35":{"n":"line one\n","t":1}},
             "hidden":{"a2z-38":{"h":1,"t":1}},
             "topics":{}}
            """;

        var result = await Import(test, "ann", bank);
        Assert.True(result.Succeeded);
        Assert.Equal((1, 3), (result.OwnQuestions, result.TopicMarks));

        await using var db = test.Open();
        var marks = await db.TopicMarks.Include(m => m.Question).ToDictionaryAsync(m => m.Question.Title);
        Assert.Equal(TopicStages.SolvedOnce | TopicStages.SolvedAlone, marks["Merge Sort"].Stages);
        Assert.Equal(TopicStages.KnowPattern, marks["Cyclic sort"].Stages);

        // The topic bank must not touch the 90-day tracker.
        Assert.Empty(await db.Progress.ToListAsync());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"hello":1}""")]
    [InlineData("""{"version":2,"questions":[]}""")]
    [InlineData("""{"version":3,"questions":"text"}""")]
    public async Task RefusesOtherFiles(string json)
    {
        await using var test = await TestDatabase.CreateAsync("ann");
        Assert.False((await Import(test, "ann", json)).Succeeded);
    }

    [Fact]
    public async Task ExportCanBeImportedIntoAnotherAccount()
    {
        await using var test = await TestDatabase.CreateAsync("ann", "bob");
        await Import(test, "ann", OldExport);

        string json;
        await using (var db = test.Open())
            json = Encoding.UTF8.GetString(await test.Backup(db).ExportAsync("ann"));

        var result = await Import(test, "bob", json);
        Assert.Equal((2, 1, 2), (result.Questions, result.OwnQuestions, result.Revisions));

        await using var check = test.Open();
        var stages = await check.Progress.Where(p => p.UserId == "bob" && p.Question.ExternalId == "a2z-35")
            .Select(p => p.Stages).SingleAsync();
        Assert.Equal(Stages.Saw | Stages.Once | Stages.Solo, stages);
    }

    [Fact]
    public async Task DeletingAnAccountLeavesTheOthersAlone()
    {
        await using var test = await TestDatabase.CreateAsync("ann", "bob");
        await Import(test, "ann", OldExport);
        await Import(test, "bob", OldExport);

        await using (var db = test.Open())
            await new AccountDataService(db, test.Clock).ResetProgressAsync("bob");

        await using (var db = test.Open())
        {
            var settings = await db.Settings.SingleAsync(s => s.UserId == "bob");
            Assert.Equal(test.Clock.Today, settings.StartDate);
            Assert.Empty(settings.DaysDone);
            await new AccountDataService(db, test.Clock).DeleteAccountAsync("bob");
        }

        await using var check = test.Open();
        Assert.Equal("ann", (await check.Users.SingleAsync()).Id);
        Assert.Equal(2, await check.Progress.CountAsync());
        Assert.Equal(Bank + 1, await check.Questions.CountAsync());
    }
}
