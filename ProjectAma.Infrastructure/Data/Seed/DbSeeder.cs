using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;

namespace ProjectAma.Infrastructure.Data.Seed;

public static class DbSeeder
{
    private const string FileName = "ProjectAma.Infrastructure.Data.Seed.questions.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Questions.AnyAsync())
            return;

        var data = ReadFile();

        var topics = data.Topics.ToDictionary(
            t => t.Name,
            t => new Topic { Name = t.Name, DisplayOrder = t.DisplayOrder });

        var companies = data.Questions
            .SelectMany(q => q.Companies)
            .Distinct()
            .ToDictionary(name => name, name => new Company { Name = name });

        foreach (var q in data.Questions)
        {
            db.Questions.Add(new Question
            {
                ExternalId = q.ExternalId,
                Title = q.Title,
                Url = q.Url,
                AlternateUrl = q.AlternateUrl,
                Difficulty = q.Difficulty,
                ProblemList = q.ProblemList,
                SheetNumber = q.SheetNumber,
                PlanOrder = q.PlanOrder,

                Topic = topics[q.Topic],
                Companies = q.Companies.Select(name => companies[name]).ToList()
            });
        }

        await db.SaveChangesAsync();

    }

    private static SeedData ReadFile()
    {
        using var stream = typeof(DbSeeder).Assembly.GetManifestResourceStream(FileName)
            ?? throw new InvalidOperationException($"Seed file not found: {FileName}");

        return JsonSerializer.Deserialize<SeedData>(stream, JsonOptions)
            ?? throw new InvalidOperationException("Seed file is empty.");
    }
}