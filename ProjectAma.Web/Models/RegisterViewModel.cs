using System.ComponentModel.DataAnnotations;
using ProjectAma.core.Entities;

namespace ProjectAma.Web.Models;

public class RegisterViewModel
{
    [EnumDataType(typeof(Level), ErrorMessage = "Choose where you are now.")]
    public Level Level { get; set; } = Level.Interview;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be 8 to 100 characters.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
