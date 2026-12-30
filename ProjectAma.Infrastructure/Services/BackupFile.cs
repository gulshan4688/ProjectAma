using System.Text.Json.Serialization;

namespace ProjectAma.Infrastructure.Services;

// The JSON shape of the old app's export (version 3). Everything is nullable,
// because the file comes from outside and may miss any part.
public class BackupFile
{
    public string? App { get; set; }
    public int Version { get; set; }
    public DateTime? Exported { get; set; }
    public BackupSettings? Settings { get; set; }
    public BackupTargets? Targets { get; set; }
    public List<BackupQuestion>? Questions { get; set; }
    public List<BackupRevision>? History { get; set; }
    public Dictionary<string, int>? Activity { get; set; }

    // Not in the old export. This app adds it, so one file holds everything.
    public TopicBankFile? TopicBank { get; set; }
}

public class BackupSettings
{
    // Not in the old export.
    public string? Level { get; set; }
    public string? StartDate { get; set; }
    public List<int>? Intervals { get; set; }
    public List<int>? DaysDone { get; set; }
    public List<string>? CustomTopics { get; set; }
}

public class BackupTargets
{
    [JsonPropertyName("daily_questions")] public int? DailyQuestions { get; set; }
    [JsonPropertyName("weekly_questions")] public int? WeeklyQuestions { get; set; }
    [JsonPropertyName("daily_revisions")] public int? DailyRevisions { get; set; }
    [JsonPropertyName("weekly_revisions")] public int? WeeklyRevisions { get; set; }
}

public class BackupQuestion
{
    [JsonPropertyName("key")] public string? Key { get; set; }
    [JsonPropertyName("builtin_id")] public string? BuiltinId { get; set; }
    [JsonPropertyName("title")] public string? Title { get; set; }
    [JsonPropertyName("url")] public string? Url { get; set; }
    [JsonPropertyName("topic")] public string? Topic { get; set; }
    [JsonPropertyName("difficulty")] public string? Difficulty { get; set; }
    [JsonPropertyName("pattern")] public string? Pattern { get; set; }
    [JsonPropertyName("notes")] public string? Notes { get; set; }
    [JsonPropertyName("date_added")] public string? DateAdded { get; set; }
    [JsonPropertyName("hidden")] public bool? Hidden { get; set; }
    [JsonPropertyName("stages")] public List<bool>? Stages { get; set; }
    [JsonPropertyName("solved_on")] public string? SolvedOn { get; set; }
    [JsonPropertyName("rev_step")] public int? RevStep { get; set; }
    [JsonPropertyName("next_revision")] public string? NextRevision { get; set; }
    [JsonPropertyName("plan_day")] public int? PlanDay { get; set; }
}

public class BackupRevision
{
    [JsonPropertyName("key")] public string? Key { get; set; }
    [JsonPropertyName("revised_on")] public string? RevisedOn { get; set; }
    [JsonPropertyName("outcome")] public string? Outcome { get; set; }
    [JsonPropertyName("revision_number")] public int? RevisionNumber { get; set; }
}

// The old "Search by Topic" data (table topic_bank): short keys, to keep that file small.
public class TopicBankFile
{
    public int V { get; set; } = 2;
    public Dictionary<string, TopicBankMark>? Marks { get; set; }
    public Dictionary<string, TopicBankAdded>? Added { get; set; }
    public Dictionary<string, TopicBankNote>? Notes { get; set; }
    public Dictionary<string, TopicBankHidden>? Hidden { get; set; }
}

public class TopicBankMark
{
    public List<int>? S { get; set; }   // three 0/1 values
}

public class TopicBankAdded
{
    public string? Title { get; set; }
    public string? Url { get; set; }
    public string? D { get; set; }      // difficulty: E, M, H or T
    public string? Topic { get; set; }
    public bool? Del { get; set; }
}

public class TopicBankNote
{
    public string? N { get; set; }
}

public class TopicBankHidden
{
    public int H { get; set; }
}
