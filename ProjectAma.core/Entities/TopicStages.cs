namespace ProjectAma.core.Entities;

// The three boxes on the Topics page. They are separate from the 90-day tracker on purpose.
[Flags]
public enum TopicStages
{
    None = 0,
    SolvedOnce = 1,
    KnowPattern = 2,
    SolvedAlone = 4
}
