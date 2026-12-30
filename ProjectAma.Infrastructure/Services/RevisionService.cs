using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;
using ProjectAma.core.Interfaces;
using ProjectAma.Infrastructure.Data;

namespace ProjectAma.Infrastructure.Services;

public class RevisionService(AppDbContext db, IUserClock clock)
{
    public async Task<RevisionBoard> GetBoardAsync(string userId)
    {
        var today = clock.Today;

        var questions = await db.Questions
            .AsNoTracking()
            .OwnedOrShared(userId)
            .NotHidden(userId)
            .Where(q => q.Progress.Any(p => p.UserId == userId && p.NextRevision != null))
            .Include(q => q.Topic)
            .Include(q => q.Progress.Where(p => p.UserId == userId))
            .ToListAsync();

        // Oldest first. On the same day, the weakest question comes first.
        var rows = questions
            .Select(q => new QuestionRow(q, q.ProgressOrEmpty(userId), null))
            .OrderBy(r => r.Progress.NextRevision)
            .ThenBy(r => r.Progress.Stages)
            .ToList();

        var doneToday = await db.Revisions
            .AsNoTracking()
            .Include(r => r.Question).ThenInclude(q => q.Topic)
            .Where(r => r.UserId == userId && r.RevisedOn == today)
            .OrderByDescending(r => r.Id)
            .ToListAsync();

        return new RevisionBoard(
            rows.Where(r => r.Progress.NextRevision < today).ToList(),
            rows.Where(r => r.Progress.NextRevision == today).ToList(),
            doneToday,
            rows.Where(r => r.Progress.NextRevision > today).ToList());
    }

    public Task<int> CountDueAsync(string userId)
    {
        var today = clock.Today;

        return db.Questions
            .OwnedOrShared(userId)
            .NotHidden(userId)
            .CountAsync(q => q.Progress.Any(p => p.UserId == userId && p.NextRevision <= today));
    }

    public Task<List<Revision>> GetHistoryAsync(string userId, int take) =>
        db.Revisions
            .AsNoTracking()
            .Include(r => r.Question)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.RevisedOn)
            .ThenByDescending(r => r.Id)
            .Take(take)
            .ToListAsync();
}
