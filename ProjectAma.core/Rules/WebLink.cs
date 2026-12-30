namespace ProjectAma.core.Rules;

public static class WebLink
{
    // Only http and https. This keeps "javascript:" links out of the pages.
    public static bool IsValid(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
