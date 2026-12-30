using System.ComponentModel.DataAnnotations;
using ProjectAma.core.Entities;

namespace ProjectAma.Web.Models;

public class SettingsViewModel
{
    [EnumDataType(typeof(Level), ErrorMessage = "Choose a level.")]
    public Level Level { get; set; }

    [Display(Name = "Start date (Day 1)")]
    [DataType(DataType.Date)]
    public DateOnly StartDate { get; set; }

    [Required]
    [Display(Name = "Revision intervals (days)")]
    public string Intervals { get; set; } = string.Empty;

    [Range(0, 500)]
    [Display(Name = "Questions a day")]
    public int DailyQuestions { get; set; }

    [Range(0, 3000)]
    [Display(Name = "Questions a week")]
    public int WeeklyQuestions { get; set; }

    [Range(0, 500)]
    [Display(Name = "Revisions a day")]
    public int DailyRevisions { get; set; }

    [Range(0, 3000)]
    [Display(Name = "Revisions a week")]
    public int WeeklyRevisions { get; set; }

    // Shown on the page. Not posted back.
    public List<Question> Hidden { get; set; } = [];
}

public class ChangePasswordViewModel
{
    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be 8 to 100 characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm new password")]
    [Compare(nameof(NewPassword), ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class DeleteAccountViewModel
{
    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Your password")]
    public string Password { get; set; } = string.Empty;
}
