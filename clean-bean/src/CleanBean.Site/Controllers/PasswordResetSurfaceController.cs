using CleanBean.Site.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Mail;
using Umbraco.Cms.Core.Models.Email;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Cms.Web.Website.Controllers;
using Umbraco.Extensions;

namespace CleanBean.Site.Controllers;

/// <summary>
/// Forgot password and reset password. The forgot handler gives the same
/// answer whether or not the account exists, so nobody can use it to find
/// out who has an account. With no SMTP set up, IEmailSender quietly sends
/// nothing, so in Development we log the reset link instead. Reset tokens
/// last 24 hours, Identity's default, which backoffice users share, so we
/// leave it alone.
/// </summary>
public class PasswordResetSurfaceController : SurfaceController
{
    private readonly IMemberManager _memberManager;
    private readonly IEmailSender _emailSender;
    private readonly IHostEnvironment _hostEnvironment;
    private readonly ILogger<PasswordResetSurfaceController> _logger;
    private readonly WebRoutingSettings _webRoutingSettings;

    public PasswordResetSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberManager memberManager,
        IEmailSender emailSender,
        IHostEnvironment hostEnvironment,
        ILogger<PasswordResetSurfaceController> logger,
        IOptions<WebRoutingSettings> webRoutingSettings)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _memberManager = memberManager;
        _emailSender = emailSender;
        _hostEnvironment = hostEnvironment;
        _logger = logger;
        _webRoutingSettings = webRoutingSettings.Value;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleForgotPassword(ForgotPasswordFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        var email = model.Email.Trim();

        MemberIdentityUser? member = await _memberManager.FindByEmailAsync(email);
        if (member is not null)
        {
            var token = await _memberManager.GeneratePasswordResetTokenAsync(member);
            IPublishedContent? resetPage = UmbracoContext.Content?.GetById(Constants.CleanBeanContent.ResetPasswordPage);

            // The site's own address, from UmbracoApplicationUrl. Never the
            // address in the request, because a stranger can set that.
            var siteUrl = _webRoutingSettings.UmbracoApplicationUrl;
            if (resetPage is not null && !string.IsNullOrEmpty(siteUrl))
            {
                var resetUrl = siteUrl.TrimEnd('/') + resetPage.Url(mode: UrlMode.Relative)
                    + QueryString.Create([
                        new KeyValuePair<string, string?>("email", email),
                        new KeyValuePair<string, string?>("token", token),
                    ]);

                if (_emailSender.IsEmailConfigured())
                {
                    var message = new EmailMessage(
                        from: null,
                        to: email,
                        subject: "Reset your Clean Bean password",
                        body: $"Hello,\n\nSomeone asked to reset the password for the Clean Bean account under this address. If that was you, use this link within 24 hours:\n\n{resetUrl}\n\nIf it wasn't you, you can safely ignore this email.\n\nClean Bean",
                        isBodyHtml: false);

                    try
                    {
                        await _emailSender.SendAsync(message, "PasswordReset");
                    }
                    catch (Exception ex)
                    {
                        // Same answer as always, or an error page would tell
                        // a stranger this account exists.
                        _logger.LogError(ex, "The password reset email to {Email} failed.", email);
                    }
                }
                else if (_hostEnvironment.IsDevelopment())
                {
                    _logger.LogInformation("No SMTP configured. Password reset link for {Email}: {ResetUrl}", email, resetUrl);
                }
            }
        }

        // Always the same outcome whether or not the account exists.
        TempData["ForgotPasswordSentTo"] = email;
        return RedirectToCurrentUmbracoUrl();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleResetPassword(ResetPasswordFormModel model)
    {
        const string InvalidLinkCopy = "That reset link is no longer valid. Request a new one from the forgot password page.";

        if (string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Token))
        {
            ModelState.AddModelError(string.Empty, InvalidLinkCopy);
        }

        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        MemberIdentityUser? member = await _memberManager.FindByEmailAsync(model.Email.Trim());
        if (member is not null)
        {
            IdentityResult result = await _memberManager.ResetPasswordAsync(member, model.Token, model.Password);
            if (result.Succeeded)
            {
                TempData["ResetPasswordSuccess"] = true;
                return RedirectToCurrentUmbracoUrl();
            }
        }

        ModelState.AddModelError(string.Empty, InvalidLinkCopy);
        return CurrentUmbracoPage();
    }
}
