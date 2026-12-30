namespace ProjectAma.core.Entities;

public enum RevisionOutcome
{
    Recalled = 1,
    Forgot = 2
}

// History: one row per question per day.
public class Revision
{
    public int Id { get; set; }

    public required string UserId { get; set; }

    public int QuestionId { get; set; }

    public Question Question { get; set; } = null!;

    public DateOnly RevisedOn { get; set; }

    public RevisionOutcome Outcome { get; set; }

    public int Number { get; set; }
}
