using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Interfaces;
using ProjectAma.Infrastructure.Data;

namespace ProjectAma.Infrastructure.Services;

// Reset and delete. Both run in one transaction, so a failure half way changes nothing.
public class AccountDataService(AppDbContext db, IUserClock clock)
{
    public Task ResetProgressAsync(string userId) => InTransactionAsync(async () =>
    {
        await DeleteOwnedDataAsync(userId);

        // The plan starts again today. Targets and revision intervals stay.
        await db.Settings.Where(s => s.UserId == userId).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.StartDate, clock.Today)
            .SetProperty(x => x.DaysDone, new List<int>()));
    });

    public Task DeleteAccountAsync(string userId) => InTransactionAsync(async () =>
    {
        await DeleteOwnedDataAsync(userId);

        // Settings and Identity's own rows go with the user (cascade).
        await db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync();
    });

    private async Task DeleteOwnedDataAsync(string userId)
    {
        await db.Revisions.Where(r => r.UserId == userId).ExecuteDeleteAsync();
        await db.Progress.Where(p => p.UserId == userId).ExecuteDeleteAsync();
        await db.TopicMarks.Where(m => m.UserId == userId).ExecuteDeleteAsync();
        await db.Activity.Where(a => a.UserId == userId).ExecuteDeleteAsync();
        await db.Questions.Where(q => q.OwnerId == userId).ExecuteDeleteAsync();
        await db.Topics.Where(t => t.OwnerId == userId).ExecuteDeleteAsync();
    }

    // With retry-on-failure switched on, EF Core wants the whole transaction inside its strategy,
    // so that it can run all of it again.
    private Task InTransactionAsync(Func<Task> work) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync();
            await work();
            await transaction.CommitAsync();
        });
}
