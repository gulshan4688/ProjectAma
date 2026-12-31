using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ProjectAma.Web.Services;

// Limits against bots, and the headers that tell the browser what this site may do.
public static class Protection
{
    public const string SignUp = "sign-up";
    public const string LogIn = "log-in";

    // The numbers can be changed in the settings, for example Limits__SignUpsPerHour on the server.
    // They are counted in memory, so a restart starts them again.
    public static void AddAccountLimits(this RateLimiterOptions options, IConfiguration configuration)
    {
        // Each address gets a few sign-ups an hour. A shared network, like a college, still has room.
        options.AddPolicy(SignUp, context => Window(ClientAddress(context),
            configuration.GetValue("Limits:SignUpsPerHour", 10), TimeSpan.FromHours(1)));

        // The lock after 5 wrong passwords protects one account. This stops one address from trying many accounts.
        options.AddPolicy(LogIn, context => Window(ClientAddress(context),
            configuration.GetValue("Limits:LoginsPerTenMinutes", 30), TimeSpan.FromMinutes(10)));

        // For the whole site, in case the sign-ups come from many addresses at once.
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            HttpMethods.IsPost(context.Request.Method) && context.Request.Path.StartsWithSegments("/Account/Register")
                ? Window("all sign-ups", configuration.GetValue("Limits:SignUpsPerDay", 200), TimeSpan.FromDays(1))
                : RateLimitPartition.GetNoLimiter(""));
    }

    private static RateLimitPartition<string> Window(string key, int limit, TimeSpan length) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = length
        });

    private static string ClientAddress(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address is null)
            return "unknown";

        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        // One home gets a whole block of IPv6 addresses. The first half names the block.
        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes(), 0, 8)
            : address.ToString();
    }

    public static void UseSecurityHeaders(this WebApplication app)
    {
        // Visual Studio's hot reload and Browser Link talk to other local ports.
        var tools = app.Environment.IsDevelopment() ? " http://localhost:* https://localhost:* ws://localhost:* wss://localhost:*" : "";

        // Only this site's own files may run. If someone ever got a script into a page, the browser would refuse it.
        // Styles may stand in the HTML, because the progress bars set their width there.
        var policy = string.Join("; ",
            "default-src 'self'",
            $"script-src 'self'{tools}",
            "style-src 'self' 'unsafe-inline'",
            "img-src 'self' data:",
            $"connect-src 'self'{tools}",
            "object-src 'none'",
            "base-uri 'self'",
            "form-action 'self'",
            "frame-ancestors 'none'");

        app.Use((context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = policy;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
            return next(context);
        });
    }
}
