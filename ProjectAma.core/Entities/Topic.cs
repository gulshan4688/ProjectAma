namespace ProjectAma.core.Entities;

public class Topic
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public int DisplayOrder { get; set; }

    // null = built-in topic. Otherwise only this user sees it.
    public string? OwnerId { get; set; }

    public ICollection<Question> Questions { get; set; } = [];
}
