using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Data;

namespace ProjectAma.Infrastructure.Services;

public record TopicSummary(Topic Topic, int Total, int Solved);

public record TopicRow(Question Question, TopicMark Mark);

public record TopicPage(Topic Topic, IReadOnlyList<TopicRow> Rows, IReadOnlyList<Question> Removed);

// The Topics page: a topic-wise bank with its own three ticks, separate from the 90-day tracker.
public class TopicBankService(AppDbContext db)
{
    // Solved here means "Solved it on my own".
    public Task<List<TopicSummary>> GetTopicsAsync(string userId) =>
        db.Topics
            .AsNoTracking()
            .Where(t => t.OwnerId == null || t.OwnerId == userId)
            .OrderBy(t => t.OwnerId != null)
            .ThenBy(t => t.DisplayOrder)
            .ThenBy(t => t.Name)
            .Select(t => new TopicSummary(
                t,
                t.Questions.Count(q => (q.OwnerId == null || q.OwnerId == userId)
                    && !q.TopicMarks.Any(m => m.UserId == userId && m.IsHidden)),
                t.Questions.Count(q => (q.OwnerId == null || q.OwnerId == userId)
                    && q.TopicMarks.Any(m => m.UserId == userId && !m.IsHidden
                                          && (m.Stages & TopicStages.SolvedAlone) != 0))))
            .ToListAsync();

    public async Task<TopicPage?> GetTopicAsync(string userId, int topicId)
    {
        var topic = await db.Topics.AsNoTracking()
            .SingleOrDefaultAsync(t => t.Id == topicId && (t.OwnerId == null || t.OwnerId == userId));

        if (topic is null)
            return null;

        var questions = await db.Questions
            .AsNoTracking()
            .OwnedOrShared(userId)
            .Where(q => q.TopicId == topicId)
            .Include(q => q.TopicMarks.Where(m => m.UserId == userId))
            .OrderBy(q => q.Difficulty == Difficulty.Theory ? 0 : (int)q.Difficulty) // theory first, then easy to hard
            .ThenBy(q => q.Id)
            .ToListAsync();

        var rows = questions
            .Select(q => new TopicRow(q, q.TopicMarks.FirstOrDefault()
                                         ?? new TopicMark { UserId = userId, QuestionId = q.Id }))
            .ToLookup(r => r.Mark.IsHidden);

        return new TopicPage(topic, rows[false].ToList(), rows[true].Select(r => r.Question).ToList());
    }

    public async Task<bool> UpdateMarkAsync(string userId, int questionId, Action<TopicMark> change)
    {
        var mark = await FindAsync(userId, questionId);

        if (mark is null)
        {
            if (!await db.Questions.OwnedOrShared(userId).AnyAsync(q => q.Id == questionId))
                return false;

            mark = new TopicMark { UserId = userId, QuestionId = questionId };
            db.TopicMarks.Add(mark);

            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Two quick clicks: the other request inserted the row first. Use that one.
                db.Entry(mark).State = EntityState.Detached;
                mark = (await FindAsync(userId, questionId))!;
            }
        }

        change(mark);
        await db.SaveChangesAsync();
        return true;
    }

    // Returns false when the user already sees a topic with this name.
    public async Task<bool> AddTopicAsync(string userId, string name)
    {
        if (await db.Topics.AnyAsync(t => t.Name == name && (t.OwnerId == null || t.OwnerId == userId)))
            return false;

        db.Topics.Add(new Topic { Name = name, OwnerId = userId, DisplayOrder = 100 });
        await db.SaveChangesAsync();
        return true;
    }

    // Deleting a topic would delete its questions too, so only an empty topic can go.
    public async Task<bool> DeleteTopicAsync(string userId, int topicId) =>
        await db.Topics
            .Where(t => t.Id == topicId && t.OwnerId == userId && !t.Questions.Any())
            .ExecuteDeleteAsync() > 0;

    private Task<TopicMark?> FindAsync(string userId, int questionId) =>
        db.TopicMarks.SingleOrDefaultAsync(m => m.UserId == userId && m.QuestionId == questionId);
}
