using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Data;

namespace ProjectAma.Infrastructure.Services;

public record CompanySummary(int Id, string Name, int Total, int Solved);

public record CompanyMatch(Question Question, IReadOnlyList<Company> Companies);

public class CompanyService(AppDbContext db)
{
    public Task<List<CompanySummary>> GetAllAsync(string userId) =>
        db.Companies
            .OrderByDescending(c => c.Questions.Count)
            .ThenBy(c => c.Name)
            .Select(c => new CompanySummary(
                c.Id,
                c.Name,
                c.Questions.Count(q => !q.Progress.Any(p => p.UserId == userId && p.IsHidden)),
                c.Questions.Count(q => q.Progress.Any(p => p.UserId == userId && !p.IsHidden
                                                        && (p.Stages & Stages.Solved) != 0))))
            .ToListAsync();

    public Task<Company?> FindAsync(int id) =>
        db.Companies.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id);

    // Which companies ask this question?
    public async Task<List<CompanyMatch>> SearchQuestionsAsync(string text)
    {
        var questions = await db.Questions
            .AsNoTracking()
            .Include(q => q.Companies.OrderBy(c => c.Name))
            .Where(q => q.OwnerId == null && q.Companies.Any() && q.Title.Contains(text))
            .OrderByDescending(q => q.Companies.Count)
            .ThenBy(q => q.Title)
            .Take(20)
            .ToListAsync();

        return questions.Select(q => new CompanyMatch(q, q.Companies.ToList())).ToList();
    }
}
