using ProjectAma.core.Entities;

namespace ProjectAma.core.Interfaces;

public enum AiMode
{
    Hint = 1,
    Explain = 2,
    Review = 3
}

public record AiQuestion(string Title, string Topic, Difficulty Difficulty, string Url,
                         AiMode Mode, string? Code, string? Message,
                         Level Level, string? Statement);

public interface IAiCoach
{
    // False when no API key is set.
    bool IsEnabled { get; }

    // Gives the answer piece by piece, as Claude writes it.
    IAsyncEnumerable<string> AskAsync(AiQuestion question, CancellationToken cancellationToken);
}
