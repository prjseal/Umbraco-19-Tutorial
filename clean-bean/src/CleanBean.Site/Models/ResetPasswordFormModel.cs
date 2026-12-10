using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace CleanBean.Site.Models;

/// <summary>
/// Binds the reset password form: the new password twice, plus the email
/// and token carried over from the reset link's query string as hidden
/// inputs. A missing email or token is a broken link, not a field the
/// visitor can fix, so the controller checks those and shows one message
/// for the whole form.
/// </summary>
public class ResetPasswordFormModel
{
    public string Email { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password doesn’t meet the requirements below.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).{8,}$", ErrorMessage = "Password doesn’t meet the requirements below.")]
    public string Password { get; set; } = string.Empty;

    [FromForm(Name = "confirm-password")]
    [Required(ErrorMessage = "Confirm your password.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords don’t match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
