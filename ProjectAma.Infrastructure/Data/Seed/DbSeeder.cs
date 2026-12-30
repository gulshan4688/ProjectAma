using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;

namespace ProjectAma.Infrastructure.Data.Seed;

// Runs at every start. It adds what is missing and updates the plans, so a new version of the
// JSON files reaches a database that is already in use. It never touches users' own data.
public static class DbSeeder
{
    private const string Folder = "ProjectAma.Infrastructure.Data.Seed.";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task SeedAsync(AppDbContext db)
    {
        var data = ReadFile<SeedData>("questions.json");
        var practice = ReadFile<List<SeedPractice>>("practice.json");

        var topics = await AddTopicsAsync(db, data);
        var questions = await AddQuestionsAsync(db, data, topics);
        await AddPracticeAsync(db, practice, topics, questions);
        await db.SaveChangesAsync();

        await UpdatePlansAsync(db, data, questions);
    }

    private static async Task<Dictionary<string, Topic>> AddTopicsAsync(AppDbContext db, SeedData data)
    {
        var topics = await db.Topics.Where(t => t.OwnerId == null).ToDictionaryAsync(t => t.Name);

        foreach (var item in data.Topics)
        {
            if (!topics.TryGetValue(item.Name, out var topic))
            {
                topic = new Topic { Name = item.Name };
                topics[item.Name] = topic;
                db.Topics.Add(topic);
            }

            topic.DisplayOrder = item.DisplayOrder;
        }

        return topics;
    }

    private static async Task<Dictionary<string, Question>> AddQuestionsAsync(
        AppDbContext db, SeedData data, Dictionary<string, Topic> topics)
    {
        var questions = await db.Questions.Where(q => q.OwnerId == null).ToDictionaryAsync(q => q.ExternalId);
        var companies = await db.Companies.ToDictionaryAsync(c => c.Name);

        foreach (var q in data.Questions)
        {
            if (questions.ContainsKey(q.ExternalId))
                continue;

            var question = new Question
            {
                ExternalId = q.ExternalId,
                Title = q.Title,
                Url = q.Url,
                AlternateUrl = q.AlternateUrl,
                Difficulty = q.Difficulty,
                ProblemList = q.ProblemList,
                SheetNumber = q.SheetNumber,
                Topic = topics[q.Topic]
            };

            foreach (var name in q.Companies)
            {
                if (!companies.TryGetValue(name, out var company))
                    companies[name] = company = new Company { Name = name };

                question.Companies.Add(company);
            }

            questions[q.ExternalId] = question;
            db.Questions.Add(question);
        }

        return questions;
    }

    private static async Task AddPracticeAsync(AppDbContext db, List<SeedPractice> practice,
        Dictionary<string, Topic> topics, Dictionary<string, Question> questions)
    {
        var texts = await db.PracticeProblems.ToDictionaryAsync(p => p.QuestionId);

        foreach (var item in practice)
        {
            if (!questions.TryGetValue(item.ExternalId, out var question))
            {
                question = new Question
                {
                    ExternalId = item.ExternalId,
                    Title = item.Title,
                    Url = "",
                    Difficulty = Difficulty.Easy,
                    ProblemList = ProblemList.StarterPractice,
                    Topic = topics[item.Topic]
                };
                questions[item.ExternalId] = question;
                db.Questions.Add(question);
            }

            if (!texts.TryGetValue(question.Id, out var text))
            {
                question.Practice = new PracticeProblem
                {
                    Statement = item.Statement,
                    Input = item.Input,
                    Output = item.Output,
                    Examples = item.Examples,
                    Cpp = item.Cpp,
                    Java = item.Java
                };
                continue;
            }

            text.Statement = item.Statement;
            text.Input = item.Input;
            text.Output = item.Output;
            text.Cpp = item.Cpp;
            text.Java = item.Java;
        }
    }

    // Rewrites a level's plan only when its order in the file has changed.
    private static async Task UpdatePlansAsync(AppDbContext db, SeedData data, Dictionary<string, Question> questions)
    {
        foreach (var (name, externalIds) in data.Plans)
        {
            var level = Enum.Parse<Level>(name, ignoreCase: true);
            var wanted = externalIds.Select(id => questions[id].Id).ToList();

            var current = await db.PlanItems
                .Where(i => i.Level == level)
                .OrderBy(i => i.Position)
                .Select(i => i.QuestionId)
                .ToListAsync();

            if (current.SequenceEqual(wanted))
                continue;

            await db.PlanItems.Where(i => i.Level == level).ExecuteDeleteAsync();
            db.PlanItems.AddRange(wanted.Select((id, index) =>
                new PlanItem { Level = level, Position = index + 1, QuestionId = id }));
            await db.SaveChangesAsync();
        }
    }

    private static T ReadFile<T>(string name)
    {
        using var stream = typeof(DbSeeder).Assembly.GetManifestResourceStream(Folder + name)
            ?? throw new InvalidOperationException($"Seed file not found: {name}");

        return JsonSerializer.Deserialize<T>(stream, JsonOptions)
            ?? throw new InvalidOperationException($"Seed file is empty: {name}");
    }
}
