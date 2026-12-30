using ProjectAma.core.Entities;

namespace ProjectAma.Infrastructure.Data.Seed;

// questions.json: the bank, and the order of the questions in each level's plan.
public record SeedData(List<SeedTopic> Topics, Dictionary<string, List<string>> Plans, List<SeedQuestion> Questions);

public record SeedTopic(string Name, int DisplayOrder);

public record SeedQuestion(string ExternalId,
                           string Title,
                           string Url,
                           string? AlternateUrl,
                           Difficulty Difficulty,
                           ProblemList ProblemList,
                           string Topic,
                           int? SheetNumber,
                           List<string> Companies);

// practice.json: the starter questions with their full text and code.
public record SeedPractice(string ExternalId,
                           string Title,
                           string Topic,
                           string Statement,
                           string Input,
                           string Output,
                           List<PracticeExample> Examples,
                           string Cpp,
                           string Java);
