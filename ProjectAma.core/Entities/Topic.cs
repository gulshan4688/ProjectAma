

namespace ProjectAma.core.Entities;

public class Topic
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public int DisplayOrder { get; set; }

    public ICollection<Question> Questions { get; set; } = [];

}
