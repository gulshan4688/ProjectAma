namespace ProjectAma.core.Entities;

public class Question
{
    public int Id { get; set; }
    public required string Title { get; set; }

    public required string Url { get; set; }

    public string? AlternateUrl { get; set; }

    public Difficulty Difficulty { get; set; }

    public ProblemList ProblemList { get; set; }

    public required string ExternalId { get; set; }

    public int? SheetNumber { get; set; }

    public int? PlanOrder { get; set; }

    public int TopicId { get; set; } 

    public Topic Topic { get; set; } = null!;

    public ICollection<Company> Companies { get; set; } = [];

}
