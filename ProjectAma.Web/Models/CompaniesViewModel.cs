using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Services;

namespace ProjectAma.Web.Models;

public class CompaniesViewModel
{
    public string? Search { get; init; }
    public required List<CompanySummary> Companies { get; init; }
    public required List<CompanyMatch> Matches { get; init; }
}

public class CompanyDetailsViewModel
{
    public required Company Company { get; init; }
    public required List<QuestionRow> Rows { get; init; }
}
