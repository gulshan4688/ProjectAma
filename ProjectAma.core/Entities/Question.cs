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

    public PracticeProblem? Practice { get; set; }

    // null = part of the shared bank. Otherwise only this user sees it.
    public string? OwnerId { get; set; }

    public int TopicId { get; set; }

    public Topic Topic { get; set; } = null!;

    public ICollection<Company> Companies { get; set; } = [];

    public ICollection<PlanItem> PlanItems { get; set; } = [];

    public ICollection<QuestionProgress> Progress { get; set; } = [];

    public ICollection<TopicMark> TopicMarks { get; set; } = [];
}
