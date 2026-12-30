using ProjectAma.core.Interfaces;

namespace ProjectAma.Web.Services;

// site.js stores the browser's time zone in the "tz" cookie, for example "Asia/Kolkata".
// Without it (first visit) the default from appsettings.json is used.
public class UserClock(IHttpContextAccessor accessor, IConfiguration configuration, TimeProvider time) : IUserClock
{
    public DateOnly Today
    {
        get
        {
            var zone = Find(accessor.HttpContext?.Request.Cookies["tz"])
                ?? Find(configuration["DefaultTimeZone"])
                ?? TimeZoneInfo.Utc;

            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), zone).DateTime);
        }
    }

    private static TimeZoneInfo? Find(string? id) =>
        !string.IsNullOrEmpty(id) && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : null;
}
