using ProjectAma.core.Entities;

namespace ProjectAma.Web.Models;

public class DashboardViewModel
{
    public int PlannedCount { get; set; }
    public List<Question> TodayQuestions { get; set; } = [];
}
