using System.Runtime.CompilerServices;
using Anthropic;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Configuration;
using ProjectAma.core.Entities;
using ProjectAma.core.Interfaces;

namespace ProjectAma.Infrastructure.Ai;

// Asks Claude for a hint, an explanation or a code review.
// The key comes from user-secrets (Claude:ApiKey) or, on a server, the setting Claude__ApiKey.
public class ClaudeCoach(IConfiguration configuration) : IAiCoach
{
    private const string SystemPrompt = """
        You are a DSA interview coach inside a practice tracker. The user is preparing for
        software engineering interviews and solves the problems on LeetCode or GeeksforGeeks.

        Answer in simple words. Your answer is shown as plain text, so don't use Markdown
        headings, bold or tables. Put code on its own lines, without code fences.
        Write code in the language the user uses. If you can't tell, use C#.

        If you don't recognise the problem from its title, say so and say what you assumed.
        """;

    private readonly string? _apiKey = configuration["Claude:ApiKey"];
    private readonly string _model = configuration["Claude:Model"] ?? "claude-opus-5-5";
    private readonly string? _baseUrl = configuration["Claude:BaseUrl"];

    public bool IsEnabled => !string.IsNullOrWhiteSpace(_apiKey);

    public async IAsyncEnumerable<string> AskAsync(
        AiQuestion question, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (!IsEnabled)
            throw new InvalidOperationException("Claude:ApiKey is not set.");

        var client = string.IsNullOrWhiteSpace(_baseUrl)
            ? new AnthropicClient { ApiKey = _apiKey }
            : new AnthropicClient { ApiKey = _apiKey, BaseUrl = _baseUrl };

        var parameters = new MessageCreateParams
        {
            Model = _model,
            MaxTokens = 16000,
            System = SystemPrompt,
            OutputConfig = new BetaOutputConfig { Effort = Effort.Medium },
            // If a safety filter wrongly declines a question, another Claude model answers it.
            Betas = ["server-side-fallback-2026-07-01"],
            Fallbacks = new Default(),
            Messages = [new BetaUserMessageParam { Content = BuildPrompt(question) }]
        };

        var stopReason = "";

        await foreach (var streamEvent in client.Beta.Messages.CreateStreaming(parameters, cancellationToken))
        {
            if (streamEvent.TryPickContentBlockDelta(out var block) && block.Delta.TryPickText(out var text))
                yield return text.Text;
            else if (streamEvent.TryPickDelta(out var message))
                stopReason = message.Delta.StopReason?.Raw() ?? stopReason;
        }

        if (stopReason == "refusal")
            yield return "\n\nClaude declined to answer this one.";
        else if (stopReason == "max_tokens")
            yield return "\n\n(The answer was cut off because it got too long.)";
    }

    public static string BuildPrompt(AiQuestion question)
    {
        var task = question.Mode switch
        {
            AiMode.Hint => """
                Give me one hint that moves me forward. Don't name the full algorithm and don't show code.
                If I described what I tried, start from there. At most 80 words.
                """,
            AiMode.Explain => """
                Explain this problem: first why the brute force is too slow, then the key insight,
                then the optimal approach step by step, a short dry run, the code, and the time and
                space complexity. End with one interview follow-up question.
                """,
            _ => """
                Review my solution. Say first whether it is correct. Name the exact input that breaks it if
                there is one. Then give its time and space complexity, whether something better exists, and
                the most useful improvement. Don't rewrite it all unless it is wrong.
                """
        };

        var level = question.Level switch
        {
            Level.Starter => "just starting. Explain every term you use, and stay with loops, arrays and simple functions.",
            Level.Pro => "experienced. Skip the basics.",
            _ => "preparing for interviews."
        };

        var prompt = $"""
            Problem: {question.Title}
            Topic: {question.Topic}
            Difficulty: {question.Difficulty}
            Link: {(question.Url == "" ? "none" : question.Url)}
            My level: {level}

            {task}
            """;

        if (!string.IsNullOrWhiteSpace(question.Statement))
            prompt += $"\n\nThe question:\n{question.Statement}";

        if (!string.IsNullOrWhiteSpace(question.Code))
            prompt += $"\n\nMy code:\n<code>\n{question.Code}\n</code>";

        if (!string.IsNullOrWhiteSpace(question.Message))
            prompt += $"\n\nMy message:\n{question.Message}";

        return prompt;
    }
}
