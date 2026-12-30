using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Identity;

namespace ProjectAma.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser>(options), IDataProtectionKeyContext
{
    public DbSet<Question> Questions => Set<Question>();

    public DbSet<Topic> Topics => Set<Topic>();

    public DbSet<Company> Companies => Set<Company>();

    public DbSet<PlanItem> PlanItems => Set<PlanItem>();

    public DbSet<PracticeProblem> PracticeProblems => Set<PracticeProblem>();

    public DbSet<QuestionProgress> Progress => Set<QuestionProgress>();

    public DbSet<Revision> Revisions => Set<Revision>();

    public DbSet<UserSettings> Settings => Set<UserSettings>();

    public DbSet<DailyActivity> Activity => Set<DailyActivity>();

    public DbSet<TopicMark> TopicMarks => Set<TopicMark>();

    // The keys that encrypt the login cookie. In the database they survive a restart or a redeploy.
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
