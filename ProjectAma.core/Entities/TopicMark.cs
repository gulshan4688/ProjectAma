namespace ProjectAma.core.Entities;

// Topics page only: its own ticks, notes and removals, kept apart from QuestionProgress.
public class TopicMark
{
    public int Id { get; set; }

    public required string UserId { get; set; }

    public int QuestionId { get; set; }

    public Question Question { get; set; } = null!;

    public TopicStages Stages { get; set; }

    public string Notes { get; set; } = "";

    public bool IsHidden { get; set; }
}
