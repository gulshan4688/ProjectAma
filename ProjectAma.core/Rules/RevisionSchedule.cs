using ProjectAma.core.Entities;

namespace ProjectAma.core.Rules;

// Spaced repetition: remember it and the gap grows, forget it and the gap starts again.
public static class RevisionSchedule
{
    public static void SetStage(QuestionProgress progress, Stages stage, bool on,
                                IReadOnlyList<int> intervals, DateOnly today)
    {
        var wasSolved = progress.IsSolved;

        progress.Stages = on ? progress.Stages | stage : progress.Stages & ~stage;

        if (progress.IsSolved && !wasSolved)
            progress.SolvedOn ??= today;

        // The first tick of Saw, Once or Solo plans the first revision.
        var startsRevision = stage is Stages.Saw or Stages.Once or Stages.Solo;

        if (on && startsRevision && progress.NextRevision is null && progress.RevisionCount == 0)
        {
            progress.RevisionStep = 0;
            progress.NextRevision = today.AddDays(intervals[0]);
        }
    }

    public static void Revise(QuestionProgress progress, RevisionOutcome outcome,
                              IReadOnlyList<int> intervals, DateOnly today)
    {
        progress.RevisionStep = outcome == RevisionOutcome.Recalled
            ? Math.Min(progress.RevisionStep + 1, intervals.Count - 1)
            : 0;

        progress.NextRevision = today.AddDays(intervals[progress.RevisionStep]);
    }
}
