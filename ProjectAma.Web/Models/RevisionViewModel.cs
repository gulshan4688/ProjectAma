using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Services;

namespace ProjectAma.Web.Models;

public record RevisionViewModel(RevisionBoard Board, List<Revision> History);
