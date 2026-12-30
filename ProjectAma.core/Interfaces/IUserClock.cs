namespace ProjectAma.core.Interfaces;

// "Today" where the user is. The server may run in UTC, so DateTime.Today would be wrong.
public interface IUserClock
{
    DateOnly Today { get; }
}
