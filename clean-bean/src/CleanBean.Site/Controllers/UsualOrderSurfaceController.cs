using CleanBean.Site.Extensions;
using CleanBean.Site.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Cms.Web.Website.Controllers;

namespace CleanBean.Site.Controllers;

/// <summary>
/// Saves the "your usual" form to the six usual properties on the
/// member's own node (the Member type in uSync/v19/MemberTypes).
/// </summary>
public class UsualOrderSurfaceController : SurfaceController
{
    private readonly IMemberManager _memberManager;
    private readonly IMemberService _memberService;
    private readonly ILogger<UsualOrderSurfaceController> _logger;

    public UsualOrderSurfaceController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberManager memberManager,
        IMemberService memberService,
        ILogger<UsualOrderSurfaceController> logger)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _memberManager = memberManager;
        _memberService = memberService;
        _logger = logger;
    }

    // Only members of the Customers group can post, the same group that
    // Public Access lets through to the page.
    [UmbracoMemberAuthorize("", Constants.CleanBeanContent.CustomersGroup, "")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleSaveUsual(UsualOrderFormModel model)
    {
        // The drink must be a real drinks menu Library element: its key,
        // found through the Menu page's drinksCategories.
        if (!Guid.TryParse(model.Drink, out Guid drinkKey) || CurrentPage.FindDrink(drinkKey) is null)
        {
            ModelState.AddModelError("Drink", "Choose a drink from the menu.");
        }

        // Milk and size must be options the form really shows. Both are
        // selects with no error slot of their own, and only a tampered
        // post can fail this, so the errors are for the whole form.
        if (!Constants.UsualOrderOptions.Milk.Contains(model.Milk, StringComparer.Ordinal))
        {
            ModelState.AddModelError(string.Empty, "Choose a milk from the list.");
        }

        if (!Constants.UsualOrderOptions.Size.Contains(model.Size, StringComparer.Ordinal))
        {
            ModelState.AddModelError(string.Empty, "Choose a size from the list.");
        }

        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        MemberIdentityUser? user = await _memberManager.GetCurrentMemberAsync();
        IMember? member = user is null ? null : (await _memberService.GetByKeysAsync(user.Key)).FirstOrDefault();
        if (member is null)
        {
            return RedirectToUmbracoPage(Constants.CleanBeanContent.LoginPage);
        }

        // SetValue throws on an alias the Member type doesn't have, so a
        // site whose Member type never got the usual properties (its uSync
        // import hasn't run) gets a friendly form error, not a 500.
        if (!member.HasProperty("usualDrink"))
        {
            _logger.LogError(
                "The Member type is missing the usual properties. Run a uSync import on this site.");
            ModelState.AddModelError(
                string.Empty, "Saving isn't available right now. Please try again later.");
            return CurrentUmbracoPage();
        }

        member.SetValue("usualDrink", drinkKey.ToString("D"));
        member.SetValue("usualMilk", model.Milk);
        member.SetValue("usualSize", model.Size);
        member.SetValue("usualExtraShot", model.ExtraShot);
        member.SetValue("usualAddBake", model.AddBake);
        member.SetValue("usualNotes", model.Notes ?? string.Empty);
        _memberService.Save(member);

        TempData["UsualSaved"] = true;
        return RedirectToCurrentUmbracoUrl();
    }
}
