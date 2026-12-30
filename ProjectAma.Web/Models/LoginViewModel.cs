using System.ComponentModel.DataAnnotations;

namespace ProjectAma.Web.Models;

public class LoginViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    // The page the user wanted before being sent to login.
    public string? ReturnUrl { get; set; }
}
