namespace ProjectAma.core.Entities;

// The full text of a starter question. It has no link: the user copies the code
// and writes the one empty function in their own editor.
public class PracticeProblem
{
    // Also the primary key: a question has at most one practice text.
    public int QuestionId { get; set; }

    public required string Statement { get; set; }

    public required string Input { get; set; }

    public required string Output { get; set; }

    public List<PracticeExample> Examples { get; set; } = [];

    public required string Cpp { get; set; }

    public required string Java { get; set; }
}

public class PracticeExample
{
    public required string Input { get; set; }

    public required string Output { get; set; }
}
