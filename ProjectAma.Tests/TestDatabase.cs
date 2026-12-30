using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Interfaces;
using ProjectAma.Infrastructure.Data;
using ProjectAma.Infrastructure.Data.Seed;
using ProjectAma.Infrastructure.Identity;
using ProjectAma.Infrastructure.Services;

namespace ProjectAma.Tests;

public class FakeClock : IUserClock
{
    public DateOnly Today { get; set; } = new(2026, 1, 6); // a Tuesday
}

// A new SQLite database in memory for every test, filled with the real question bank.
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public FakeClock Clock { get; } = new();

    public static async Task<TestDatabase> CreateAsync(params string[] users)
    {
        var test = new TestDatabase();
        await test._connection.OpenAsync();

        await using var db = test.Open();
        await db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(db);

        foreach (var user in users)
            db.Users.Add(new AppUser { Id = user, UserName = user, Email = $"{user}@example.com" });

        await db.SaveChangesAsync();
        return test;
    }

    // A new context for every step, like a new request in the real app.
    public AppDbContext Open() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public SettingsService Settings(AppDbContext db) => new(db, Clock);
    public ProgressService Progress(AppDbContext db) => new(db, Settings(db), Clock);
    public PlanService Plan(AppDbContext db) => new(db, Settings(db), Clock);
    public RevisionService Revisions(AppDbContext db) => new(db, Clock);
    public QuestionService Questions(AppDbContext db) => new(db, Settings(db), Clock);
    public BackupService Backup(AppDbContext db) => new(db, Settings(db));
    public DashboardService Dashboard(AppDbContext db) =>
        new(db, Settings(db), Plan(db), Revisions(db), Clock);

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
