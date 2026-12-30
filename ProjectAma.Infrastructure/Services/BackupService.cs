using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ProjectAma.core.Entities;
using ProjectAma.core.Rules;
using ProjectAma.Infrastructure.Data;

namespace ProjectAma.Infrastructure.Services;

public class ImportResult
{
    public string? Error { get; set; }
    public int Questions { get; set; }
    public int OwnQuestions { get; set; }
    public int Revisions { get; set; }
    public int TopicMarks { get; set; }
    public List<string> Notes { get; } = [];

    public bool Succeeded => Error is null;
}

// Export, and import of the old app's files. Import adds and overwrites, it never deletes,
// so importing the same file twice gives the same result.
public class BackupService(AppDbContext db, SettingsService settingsService)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    // The old app had 22 topic names. These are the ones that are spelled differently here.
    private static readonly Dictionary<string, string> OldTopicNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Linked List"] = "LinkedList",
        ["Stack"] = "Stack and Queues",
        ["Queue"] = "Stack and Queues",
        ["Two Pointers"] = "Sliding Window & Two Pointer",
        ["Sliding Window"] = "Sliding Window & Two Pointer",
        ["Trees"] = "Binary Trees",
        ["Binary Search Tree"] = "Binary Search Trees",
        ["Heap / Priority Queue"] = "Heaps",
        ["Greedy"] = "Greedy Algorithms",
        ["Trie"] = "Tries",
        ["Bit Manipulation"] = "Bit Manipulation & Math",
        ["Maths"] = "Bit Manipulation & Math"
    };

    public async Task<ImportResult> ImportAsync(string userId, Stream file)
    {
        var result = new ImportResult();
        BackupFile? backup;

        try
        {
            using var document = await JsonDocument.ParseAsync(file);
            var root = document.RootElement;

            // Two files are accepted: the export (has "questions") and the topic bank (has "marks").
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("marks", out _))
                backup = new BackupFile { TopicBank = root.Deserialize<TopicBankFile>(JsonOptions) };
            else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("questions", out _))
                backup = root.Deserialize<BackupFile>(JsonOptions);
            else
                backup = null;
        }
        catch (JsonException)
        {
            backup = null;
        }

        if (backup is null || (backup.Questions is not null && backup.Version != 3))
        {
            result.Error = "This is not an Export JSON (version 3) or a topic-bank file. Nothing was changed.";
            return result;
        }

        // First, because it may save a new settings row. After this nothing is saved until the end.
        var settings = await settingsService.GetAsync(userId);
        var context = await LoadContextAsync(userId);

        ImportQuestions(backup, context, result);
        ImportRevisions(backup, context, result);
        ImportTopicBank(backup.TopicBank, context, result);
        await ImportSettingsAsync(backup, settings, context);

        // One SaveChanges is one transaction: either all of the file is imported or none of it.
        await db.SaveChangesAsync();
        return result;
    }

    public async Task<byte[]> ExportAsync(string userId)
    {
        var settings = await settingsService.GetAsync(userId);

        var progress = await db.Progress.AsNoTracking()
            .Include(p => p.Question).ThenInclude(q => q.Topic)
            .Where(p => p.UserId == userId)
            .ToListAsync();

        // The user's own questions are exported even when they have no progress yet.
        var untouched = await db.Questions.AsNoTracking()
            .Include(q => q.Topic)
            .Where(q => q.OwnerId == userId && !q.Progress.Any(p => p.UserId == userId))
            .ToListAsync();

        var revisions = await db.Revisions.AsNoTracking()
            .Include(r => r.Question)
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.RevisedOn)
            .ToListAsync();

        var marks = await db.TopicMarks.AsNoTracking()
            .Include(m => m.Question)
            .Where(m => m.UserId == userId)
            .ToListAsync();

        var customTopics = await db.Topics.AsNoTracking()
            .Where(t => t.OwnerId == userId)
            .Select(t => t.Name)
            .ToListAsync();

        var activity = await db.Activity.AsNoTracking()
            .Where(a => a.UserId == userId)
            .ToListAsync();

        var backup = new BackupFile
        {
            App = "dsa-mastery",
            Version = 3,
            Exported = DateTime.UtcNow,
            Settings = new BackupSettings
            {
                Level = settings.Level.ToString(),
                StartDate = Iso(settings.StartDate),
                Intervals = settings.Intervals,
                DaysDone = settings.DaysDone,
                CustomTopics = customTopics
            },
            Targets = new BackupTargets
            {
                DailyQuestions = settings.DailyQuestions,
                WeeklyQuestions = settings.WeeklyQuestions,
                DailyRevisions = settings.DailyRevisions,
                WeeklyRevisions = settings.WeeklyRevisions
            },
            Questions =
            [
                .. progress.Select(p => ToBackup(p.Question, p)),
                .. untouched.Select(q => ToBackup(q, new QuestionProgress { UserId = userId }))
            ],
            History = revisions.Select(r => new BackupRevision
            {
                Key = r.Question.ExternalId,
                RevisedOn = Iso(r.RevisedOn),
                Outcome = r.Outcome == RevisionOutcome.Forgot ? "forgot" : "recalled",
                RevisionNumber = r.Number
            }).ToList(),
            Activity = activity.ToDictionary(a => Iso(a.Day), a => a.Count),
            TopicBank = new TopicBankFile
            {
                Marks = marks.Where(m => m.Stages != 0).ToDictionary(m => m.Question.ExternalId, m => new TopicBankMark
                {
                    S = StageLabels.Topic.Select(s => m.Stages.HasFlag(s.Stage) ? 1 : 0).ToList()
                }),
                Notes = marks.Where(m => m.Notes != "").ToDictionary(m => m.Question.ExternalId, m => new TopicBankNote { N = m.Notes }),
                Hidden = marks.Where(m => m.IsHidden).ToDictionary(m => m.Question.ExternalId, _ => new TopicBankHidden { H = 1 })
            }
        };

        return JsonSerializer.SerializeToUtf8Bytes(backup, JsonOptions);
    }

    private static BackupQuestion ToBackup(Question question, QuestionProgress progress)
    {
        var isOwn = question.OwnerId is not null;

        return new BackupQuestion
        {
            Key = question.ExternalId,
            BuiltinId = isOwn ? null : question.ExternalId,
            Title = isOwn ? question.Title : null,
            Url = isOwn ? question.Url : null,
            Topic = isOwn ? question.Topic.Name : null,
            Difficulty = isOwn ? question.Difficulty.ToString()[..1] : null,
            Pattern = progress.Pattern,
            Notes = progress.Notes,
            Hidden = progress.IsHidden,
            Stages = StageLabels.All.Select(s => progress.Stages.HasFlag(s.Stage)).ToList(),
            SolvedOn = Iso(progress.SolvedOn),
            RevStep = progress.RevisionStep,
            NextRevision = Iso(progress.NextRevision),
            PlanDay = progress.PlanDay
        };
    }

    // ---------- import, part by part ----------

    // Everything the import compares against, loaded once instead of one query per question.
    private class ImportContext
    {
        public required string UserId { get; init; }
        public required Dictionary<string, Question> ByExternalId { get; init; }
        public required Dictionary<string, Question> OwnByTitle { get; init; }
        public required Dictionary<string, Topic> Topics { get; init; }
        public required Dictionary<Question, QuestionProgress> Progress { get; init; }
        public required Dictionary<Question, TopicMark> Marks { get; init; }
        public required List<Revision> Revisions { get; init; }

        // Key in the file -> question here. Filled while importing.
        public Dictionary<string, Question> ByFileKey { get; } = [];
    }

    private async Task<ImportContext> LoadContextAsync(string userId)
    {
        var questions = await db.Questions.OwnedOrShared(userId).ToListAsync();
        var topics = await db.Topics.Where(t => t.OwnerId == null || t.OwnerId == userId).ToListAsync();

        return new ImportContext
        {
            UserId = userId,
            ByExternalId = questions.ToDictionary(q => q.ExternalId),
            OwnByTitle = questions.Where(q => q.OwnerId == userId)
                .GroupBy(q => Normalize(q.Title))
                .ToDictionary(g => g.Key, g => g.First()),
            Topics = topics.GroupBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase),
            Progress = await db.Progress.Where(p => p.UserId == userId).ToDictionaryAsync(p => p.Question),
            Marks = await db.TopicMarks.Where(m => m.UserId == userId).ToDictionaryAsync(m => m.Question),
            Revisions = await db.Revisions.Where(r => r.UserId == userId).ToListAsync()
        };
    }

    private void ImportQuestions(BackupFile backup, ImportContext context, ImportResult result)
    {
        var unknown = 0;
        var edited = 0;

        foreach (var item in backup.Questions ?? [])
        {
            if (item is null)
                continue;

            Question? question;

            if (!string.IsNullOrEmpty(item.BuiltinId))
            {
                question = context.ByExternalId.GetValueOrDefault(item.BuiltinId);

                if (!string.IsNullOrEmpty(item.Title) || !string.IsNullOrEmpty(item.Url))
                    edited++;
            }
            else
            {
                question = GetOrAddOwn(context, item.Title, item.Url, item.Topic, item.Difficulty, result);
            }

            if (question is null)
            {
                unknown++;
                continue;
            }

            context.ByFileKey[item.Key ?? question.ExternalId] = question;

            var progress = GetOrAddProgress(context, question);
            progress.Stages = ToStages(item.Stages);
            progress.SolvedOn = ToDate(item.SolvedOn);
            progress.RevisionStep = Math.Max(0, item.RevStep ?? 0);
            progress.NextRevision = ToDate(item.NextRevision);
            progress.PlanDay = item.PlanDay is >= 1 and <= PlanSchedule.TotalDays ? item.PlanDay : null;
            progress.Notes = item.Notes ?? "";
            progress.Pattern = Cut(item.Pattern, 120);
            progress.IsHidden = item.Hidden ?? false;
            result.Questions++;
        }

        if (unknown > 0)
            result.Notes.Add($"{unknown} questions were skipped: not in the bank, or missing a title.");

        if (edited > 0)
            result.Notes.Add($"{edited} built-in questions had an edited title or link in the old app. Their progress was imported, the edits were not.");
    }

    private void ImportRevisions(BackupFile backup, ImportContext context, ImportResult result)
    {
        var known = context.Revisions.Select(r => (r.Question, r.RevisedOn)).ToHashSet();
        var changed = new HashSet<Question>();

        foreach (var item in backup.History ?? [])
        {
            if (item?.Key is null || ToDate(item.RevisedOn) is not { } day)
                continue;

            if (!context.ByFileKey.TryGetValue(item.Key, out var question) || !known.Add((question, day)))
                continue;

            var revision = new Revision
            {
                UserId = context.UserId,
                Question = question,
                RevisedOn = day,
                Outcome = item.Outcome == "forgot" ? RevisionOutcome.Forgot : RevisionOutcome.Recalled
            };

            db.Revisions.Add(revision);
            context.Revisions.Add(revision);
            changed.Add(question);
            result.Revisions++;
        }

        // Old and new rows are mixed now, so number them again by date.
        foreach (var question in changed)
        {
            var ordered = context.Revisions.Where(r => r.Question == question).OrderBy(r => r.RevisedOn).ToList();

            for (var i = 0; i < ordered.Count; i++)
                ordered[i].Number = i + 1;

            GetOrAddProgress(context, question).RevisionCount = ordered.Count;
        }
    }

    private void ImportTopicBank(TopicBankFile? bank, ImportContext context, ImportResult result)
    {
        if (bank is null)
            return;

        // Questions the user added on the old Topics page. They come first, so their marks find them.
        foreach (var (key, item) in bank.Added ?? [])
        {
            if (item is null || item.Del == true)
                continue;

            var question = GetOrAddOwn(context, item.Title, item.Url, item.Topic, item.D, result);
            if (question is not null)
                context.ByFileKey[key] = question;
        }

        var touched = new HashSet<TopicMark>();

        TopicMark? MarkFor(string key)
        {
            var question = context.ByFileKey.GetValueOrDefault(key) ?? context.ByExternalId.GetValueOrDefault(key);
            if (question is null)
                return null;

            if (!context.Marks.TryGetValue(question, out var mark))
            {
                mark = new TopicMark { UserId = context.UserId, Question = question };
                context.Marks[question] = mark;
                db.TopicMarks.Add(mark);
            }

            touched.Add(mark);
            return mark;
        }

        foreach (var (key, item) in bank.Marks ?? [])
        {
            if (item?.S is null || MarkFor(key) is not { } mark)
                continue;

            mark.Stages = TopicStages.None;
            for (var i = 0; i < Math.Min(item.S.Count, StageLabels.Topic.Count); i++)
                if (item.S[i] != 0)
                    mark.Stages |= StageLabels.Topic[i].Stage;
        }

        foreach (var (key, item) in bank.Notes ?? [])
            if (item?.N is not null && MarkFor(key) is { } mark)
                mark.Notes = item.N;

        foreach (var (key, item) in bank.Hidden ?? [])
            if (item is not null && MarkFor(key) is { } mark)
                mark.IsHidden = item.H != 0;

        result.TopicMarks = touched.Count;
    }

    private async Task ImportSettingsAsync(BackupFile backup, UserSettings settings, ImportContext context)
    {
        if (backup.Settings is { } from)
        {
            if (Enum.TryParse<Level>(from.Level, out var level) && Enum.IsDefined(level))
                settings.Level = level;

            settings.StartDate = ToDate(from.StartDate) ?? settings.StartDate;

            if (from.Intervals is { Count: > 0 and <= 12 } intervals && intervals.All(d => d is >= 1 and <= 365))
                settings.Intervals = intervals;

            settings.DaysDone = settings.DaysDone
                .Union((from.DaysDone ?? []).Where(d => d is >= 1 and <= PlanSchedule.TotalDays))
                .Order()
                .ToList();

            foreach (var name in from.CustomTopics ?? [])
                if (!string.IsNullOrWhiteSpace(name))
                    GetOrAddTopic(context, name);
        }

        if (backup.Targets is { } targets)
        {
            settings.DailyQuestions = Math.Clamp(targets.DailyQuestions ?? settings.DailyQuestions, 0, 500);
            settings.WeeklyQuestions = Math.Clamp(targets.WeeklyQuestions ?? settings.WeeklyQuestions, 0, 3000);
            settings.DailyRevisions = Math.Clamp(targets.DailyRevisions ?? settings.DailyRevisions, 0, 500);
            settings.WeeklyRevisions = Math.Clamp(targets.WeeklyRevisions ?? settings.WeeklyRevisions, 0, 3000);
        }

        if (backup.Activity is null)
            return;

        var existing = await db.Activity.Where(a => a.UserId == context.UserId).ToDictionaryAsync(a => a.Day);

        foreach (var (text, count) in backup.Activity)
        {
            if (count <= 0 || ToDate(text) is not { } day)
                continue;

            if (existing.TryGetValue(day, out var activity))
            {
                activity.Count = Math.Max(activity.Count, count);
            }
            else
            {
                activity = new DailyActivity { UserId = context.UserId, Day = day, Count = count };
                existing[day] = activity;
                db.Activity.Add(activity);
            }
        }
    }

    // ---------- helpers ----------

    private Question? GetOrAddOwn(ImportContext context, string? title, string? url, string? topic,
                                  string? difficulty, ImportResult result)
    {
        if (string.IsNullOrWhiteSpace(title))
            return null;

        title = Cut(title.Trim(), 200);

        // Own questions have no shared id, so the title decides whether we already have it.
        if (context.OwnByTitle.TryGetValue(Normalize(title), out var question))
            return question;

        question = new Question
        {
            Title = title,
            Url = WebLink.IsValid(url) && url!.Length <= 500 ? url : "",
            ExternalId = QuestionService.NewExternalId(),
            OwnerId = context.UserId,
            Difficulty = difficulty switch
            {
                "E" => Difficulty.Easy,
                "H" => Difficulty.Hard,
                "T" => Difficulty.Theory,
                _ => Difficulty.Medium
            },
            Topic = GetOrAddTopic(context, string.IsNullOrWhiteSpace(topic) ? "Other" : topic)
        };

        db.Questions.Add(question);
        context.OwnByTitle[Normalize(title)] = question;
        result.OwnQuestions++;
        return question;
    }

    private Topic GetOrAddTopic(ImportContext context, string name)
    {
        name = Cut(name.Trim(), 50);
        name = OldTopicNames.GetValueOrDefault(name, name);

        if (context.Topics.TryGetValue(name, out var topic))
            return topic;

        topic = new Topic { Name = name, OwnerId = context.UserId, DisplayOrder = 100 };
        db.Topics.Add(topic);
        context.Topics[name] = topic;
        return topic;
    }

    private QuestionProgress GetOrAddProgress(ImportContext context, Question question)
    {
        if (context.Progress.TryGetValue(question, out var progress))
            return progress;

        progress = new QuestionProgress { UserId = context.UserId, Question = question };
        db.Progress.Add(progress);
        context.Progress[question] = progress;
        return progress;
    }

    private static Stages ToStages(List<bool>? boxes)
    {
        var stages = Stages.None;

        for (var i = 0; i < Math.Min(boxes?.Count ?? 0, StageLabels.All.Count); i++)
            if (boxes![i])
                stages |= StageLabels.All[i].Stage;

        return stages;
    }

    private static DateOnly? ToDate(string? text) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? Iso(DateOnly? date) => date is null ? null : Iso(date.Value);

    private static string Cut(string? text, int length) =>
        text is null ? "" : text.Length <= length ? text : text[..length];

    private static string Normalize(string title) =>
        string.Join(' ', title.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
