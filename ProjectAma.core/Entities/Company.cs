namespace ProjectAma.core.Entities;

public class Company
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public ICollection<Question> Questions { get; set; } = [];
}
