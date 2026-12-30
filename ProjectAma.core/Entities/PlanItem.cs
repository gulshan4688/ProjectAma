namespace ProjectAma.core.Entities;

// One question at one position of one level's plan. The same question can be in several plans.
public class PlanItem
{
    public int Id { get; set; }

    public Level Level { get; set; }

    // 1, 2, 3 ... in solving order.
    public int Position { get; set; }

    public int QuestionId { get; set; }

    public Question Question { get; set; } = null!;
}
