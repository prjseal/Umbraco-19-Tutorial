using CleanBean.Site.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Cms.Web.Website.Controllers;
using Umbraco.Extensions;

namespace CleanBean.Site.Controllers;

/// <summary>
/// Log in and log out. Our own controller rather than Umbraco's stock
/// UmbLoginController, so the static site's markup and error copy stay exact.
/// </summary>
public class MemberAuthSurfaceController : SurfaceController
{
    private readonly IMemberSignInManager _signInManager;

    public MemberAuthSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberSignInManager signInManager)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _signInManager = signInManager;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleLogin(LoginFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        Microsoft.AspNetCore.Identity.SignInResult result = await _signInManager.PasswordSignInAsync(
            model.Email.Trim(), model.Password, model.Remember, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // Public Access renders this login form *at* the protected URL (a
            // rewrite, not a redirect), so when the posted-to path isn't the
            // login page's own URL the member came from a gated page: return
            // them to it. Otherwise they logged in at /log-in directly.
            var loginPageUrl = UmbracoContext.Content?.GetById(Constants.CleanBeanContent.LoginPage)?.Url();
            if (loginPageUrl is not null
                && string.Equals(HttpContext.Request.Path.Value?.TrimEnd('/'), loginPageUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToUmbracoPage(Constants.CleanBeanContent.DashboardPage);
            }

            return RedirectToCurrentUmbracoUrl();
        }

        ModelState.AddModelError(
            string.Empty,
            result.IsLockedOut
                ? "Too many failed attempts. This account is temporarily locked. Try again in a few minutes."
                : "That email and password don't match our records.");
        return CurrentUmbracoPage();
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleLogout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToUmbracoPage(Constants.CleanBeanContent.HomePage);
    }
}
