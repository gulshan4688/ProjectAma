using ProjectAma.core.Entities;

namespace ProjectAma.Infrastructure.Data.Seed;

public record SeedData(List<SeedTopic> Topics, List<SeedQuestion> Questions);

public record SeedTopic(string Name, int DisplayOrder);

public record SeedQuestion(string ExternalId, 
                           string Title, 
                           string Url, 
                           string? AlternateUrl, 
                           Difficulty Difficulty,
                           ProblemList ProblemList,
                           string Topic,
                           int? SheetNumber,
                           int? PlanOrder, 
                           List<string> Companies );



