using System.ComponentModel.DataAnnotations;
using ProjectAma.core.Interfaces;

namespace ProjectAma.Web.Models;

public class AiRequest
{
    public int QuestionId { get; set; }

    [EnumDataType(typeof(AiMode))]
    public AiMode Mode { get; set; }

    [StringLength(20000)]
    public string? Code { get; set; }

    [StringLength(2000)]
    public string? Message { get; set; }
}
