using ProjectAma.Infrastructure.Services;

namespace ProjectAma.Web.Models;

// A user gets a Dashboard. A visitor who hasn't logged in gets the Preview of one level.
public class DashboardViewModel
{
    public Dashboard? Dashboard { get; set; }
    public LevelPreview? Preview { get; set; }
}
