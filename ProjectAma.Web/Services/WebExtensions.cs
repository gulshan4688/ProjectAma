using System.Security.Claims;
using ProjectAma.core.Entities;

namespace ProjectAma.Web.Services;

public static class WebExtensions
{
    // The logged-in user's id, read from the login cookie. Never take a user id from a form or a URL.
    public static string GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("No user is logged in.");

    public static string Text(this DateOnly date) => date.ToString("ddd, d MMM");

    // The "Next revision" cell. The class colours overdue and due dates.
    public static (string Text, string Css) NextRevisionText(this QuestionProgress progress, DateOnly today)
    {
        if (progress.NextRevision is not { } next)
            return ("Not set", "text-dim");

        if (next < today)
            return ($"Overdue, {next:d MMM}", "is-overdue");

        return next == today ? ("Today", "is-due") : (next.ToString("d MMM"), "");
    }

    public static string Title(this Level level) => level switch
    {
        Level.Starter => "Just starting",
        Level.Pro => "Pro",
        _ => "Interview ready"
    };

    public static string Description(this Level level) => level switch
    {
        Level.Starter => "New to coding problems. Input and output, patterns and loops first, with ready code in C++ and Java.",
        Level.Pro => "You solve medium questions already. Two hard questions a day, up to segment trees and digit DP.",
        _ => "You know loops and arrays. The most asked interview questions, easy to hard in every topic."
    };

    public static string SiteName(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return "No link";

        var host = uri.Host.StartsWith("www.") ? uri.Host[4..] : uri.Host;

        return host switch
        {
            "leetcode.com" => "LeetCode",
            "geeksforgeeks.org" => "GFG",
            "takeuforward.org" => "TUF",
            _ => host
        };
    }
}
