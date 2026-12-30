using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;

namespace ProjectAma.Infrastructure.Services;

public static class QuestionQueries
{
    // The shared bank plus the user's own questions. Every query must start with this,
    // or one user could read another user's questions.
    public static IQueryable<Question> OwnedOrShared(this IQueryable<Question> questions, string userId) =>
        questions.Where(q => q.OwnerId == null || q.OwnerId == userId);

    public static IQueryable<Question> NotHidden(this IQueryable<Question> questions, string userId) =>
        questions.Where(q => !q.Progress.Any(p => p.UserId == userId && p.IsHidden));

    // Loads the question's place in this level's plan and this user's progress row, never anyone else's.
    public static IQueryable<Question> WithProgress(this IQueryable<Question> questions, string userId, Level level) =>
        questions
            .Include(q => q.Topic)
            .Include(q => q.PlanItems.Where(i => i.Level == level))
            .Include(q => q.Progress.Where(p => p.UserId == userId));

    // Null when the question is not in the loaded plan.
    public static int? PlanPosition(this Question question) => question.PlanItems.FirstOrDefault()?.Position;

    public static QuestionProgress ProgressOrEmpty(this Question question, string userId) =>
        question.Progress.FirstOrDefault()
        ?? new QuestionProgress { UserId = userId, QuestionId = question.Id };
}
