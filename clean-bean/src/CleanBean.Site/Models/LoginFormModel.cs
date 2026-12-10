using System.ComponentModel.DataAnnotations;

namespace CleanBean.Site.Models;

/// <summary>
/// Binds the static site's login form fields (email/password/remember); error copy
/// matches auth.js's client-side messages exactly.
/// </summary>
public class LoginFormModel
{
    [Required(ErrorMessage = "Enter a valid email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your password.")]
    public string Password { get; set; } = string.Empty;

    public bool Remember { get; set; }
}
