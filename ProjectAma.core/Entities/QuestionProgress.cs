namespace ProjectAma.core.Entities;

// One user's progress on one question. No row means "not started".
public class QuestionProgress
{
    public int Id { get; set; }

    // Only the id: core doesn't know about AppUser, which lives in Infrastructure.
    public required string UserId { get; set; }

    public int QuestionId { get; set; }

    public Question Question { get; set; } = null!;

    public Stages Stages { get; set; }

    // The first day it counted as solved. Never moved, so re-ticking can't count twice.
    public DateOnly? SolvedOn { get; set; }

    // Position in the user's revision intervals (0 = first gap).
    public int RevisionStep { get; set; }

    public DateOnly? NextRevision { get; set; }

    public int RevisionCount { get; set; }

    // Set only when the user moves a question to another day of the plan.
    public int? PlanDay { get; set; }

    public string Notes { get; set; } = "";

    public string Pattern { get; set; } = "";

    public bool IsHidden { get; set; }

    public bool IsSolved => (Stages & Stages.Solved) != 0;
}
