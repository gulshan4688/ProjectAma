namespace ProjectAma.core.Rules;

public static class Streak
{
    // Days in a row with activity. Today is allowed to be empty, because it isn't over yet.
    public static int Count(IReadOnlySet<DateOnly> activeDays, DateOnly today)
    {
        var day = activeDays.Contains(today) ? today : today.AddDays(-1);
        var count = 0;

        while (activeDays.Contains(day))
        {
            count++;
            day = day.AddDays(-1);
        }

        return count;
    }
}
