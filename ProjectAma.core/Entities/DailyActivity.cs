namespace ProjectAma.core.Entities;

// How many things the user did on a day. Drives the streak.
public class DailyActivity
{
    public required string UserId { get; set; }

    public DateOnly Day { get; set; }

    public int Count { get; set; }
}
