using Anthropic.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProjectAma.core.Interfaces;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Models;
using ProjectAma.Web.Services;

namespace ProjectAma.Web.Controllers;

[Authorize]
public class AiController(IAiCoach ai, QuestionService questions, SettingsService settings,
                          ILogger<AiController> logger) : Controller
{
    // Writes the answer to the response while Claude is still writing it.
    // Every call costs money, so each user gets a limited number an hour (see Program.cs).
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("ai")]
    public async Task Ask(AiRequest request)
    {
        Response.ContentType = "text/plain; charset=utf-8";
        var cancelled = HttpContext.RequestAborted;

        if (!ai.IsEnabled)
        {
            await FailAsync(StatusCodes.Status503ServiceUnavailable, "AI help is switched off: no API key is set.");
            return;
        }

        if (!ModelState.IsValid || (request.Mode == AiMode.Review && string.IsNullOrWhiteSpace(request.Code)))
        {
            await FailAsync(StatusCodes.Status400BadRequest, "Paste your code first (up to 20,000 characters).");
            return;
        }

        var question = (await questions.FindAsync(User.GetUserId(), request.QuestionId))?.Question;
        if (question is null)
        {
            await FailAsync(StatusCodes.Status404NotFound, "Question not found.");
            return;
        }

        var input = new AiQuestion(question.Title, question.Topic.Name, question.Difficulty, question.Url,
                                   request.Mode, request.Code, request.Message,
                                   (await settings.GetAsync(User.GetUserId())).Level, question.Practice?.Statement);

        try
        {
            await foreach (var piece in ai.AskAsync(input, cancelled))
            {
                await Response.WriteAsync(piece, cancelled);
                await Response.Body.FlushAsync(cancelled);
            }
        }
        catch (OperationCanceledException) when (cancelled.IsCancellationRequested)
        {
            // The user closed the page. Nothing to do.
        }
        catch (Exception exception) when (exception is AnthropicException or HttpRequestException)
        {
            logger.LogError(exception, "Claude request failed for question {QuestionId}", request.QuestionId);

            await FailAsync(StatusCodes.Status502BadGateway, exception switch
            {
                AnthropicUnauthorizedException => "The Claude API key was not accepted.",
                AnthropicRateLimitException => "Claude is busy right now. Try again in a minute.",
                _ => "Claude could not answer. Try again."
            });
        }
    }

    // After the first piece is sent the status code can't change any more, so only the text is added.
    private async Task FailAsync(int statusCode, string message)
    {
        if (Response.HasStarted)
            message = "\n\n" + message;
        else
            Response.StatusCode = statusCode;

        await Response.WriteAsync(message);
    }
}
