using System.ComponentModel.DataAnnotations;
using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Services;

namespace ProjectAma.Web.Models;

public class QuestionListViewModel
{
    public required QuestionFilter Filter { get; init; }
    public required PagedList<QuestionRow> Result { get; init; }
    public required List<Topic> Topics { get; init; }

    // The current filters as link values, with another page number.
    public Dictionary<string, string?> RouteForPage(int page) => new()
    {
        ["search"] = Filter.Search,
        ["topicId"] = Filter.TopicId?.ToString(),
        ["difficulty"] = Filter.Difficulty?.ToString(),
        ["list"] = Filter.List?.ToString(),
        ["status"] = Filter.Status,
        ["revision"] = Filter.Revision,
        ["section"] = Filter.Section,
        ["page"] = page.ToString()
    };
}

public class QuestionDetailsViewModel
{
    public required QuestionRow Row { get; init; }
    public required List<Revision> Revisions { get; init; }
    public bool AiEnabled { get; init; }
    public bool IsOwn => Row.Question.OwnerId is not null;
}

public class QuestionNotesForm
{
    [StringLength(120)]
    public string? Pattern { get; set; }

    [StringLength(20000)]
    public string? Notes { get; set; }
}

public class QuestionFormViewModel
{
    public int? Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Url]
    [StringLength(500)]
    [Display(Name = "Link")]
    public string? Link { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a topic.")]
    [Display(Name = "Topic")]
    public int TopicId { get; set; }

    [EnumDataType(typeof(Difficulty))]
    public Difficulty Difficulty { get; set; } = Difficulty.Medium;

    // For the dropdown. Not posted back.
    public List<Topic> Topics { get; set; } = [];
}
