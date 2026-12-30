using ProjectAma.core.Entities;

namespace ProjectAma.Infrastructure.Services;

public record StageLabel(Stages Stage, string Short, string Name);

public record TopicStageLabel(TopicStages Stage, string Short, string Name);

public static class StageLabels
{
    public static readonly IReadOnlyList<StageLabel> All =
    [
        new(Stages.Saw, "Saw", "Saw First Time"),
        new(Stages.Once, "Once", "Did Once"),
        new(Stages.Solo, "Solo", "Did By Myself"),
        new(Stages.Glance, "Glance", "Remembered Whole Approach at One Glance"),
        new(Stages.Life, "Life", "Will Remember Whole Life")
    ];

    public static readonly IReadOnlyList<TopicStageLabel> Topic =
    [
        new(TopicStages.SolvedOnce, "Once", "Solved it once"),
        new(TopicStages.KnowPattern, "Pattern", "Remembered the pattern"),
        new(TopicStages.SolvedAlone, "Alone", "Solved it on my own")
    ];
}
