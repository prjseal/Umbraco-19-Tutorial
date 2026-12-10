using System.Net;
using Microsoft.AspNetCore.Html;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace CleanBean.Site.Extensions;

public static class PublishedContentExtensions
{
    /// <summary>
    /// HTML-encodes a Textarea-backed heading and converts authored line
    /// breaks to &lt;br&gt;, so editors can break a display heading
    /// (e.g. the home hero) the way the static site's markup did.
    /// </summary>
    public static IHtmlContent NewlinesToBreaks(this string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return HtmlString.Empty;
        }

        var encoded = WebUtility.HtmlEncode(value).Replace("\r\n", "\n").Replace("\n", "<br>");
        return new HtmlString(encoded);
    }

    /// <summary>Home's direct children.</summary>
    public static IEnumerable<IPublishedContent> RootChildren(this IPublishedContent? content)
    {
        var root = content?.Root();
        return root?.Children() ?? [];
    }

    /// <summary>The site's one SiteSettings node: Home's first child of that type.</summary>
    public static SiteSettings? SiteSettings(this IPublishedContent? content)
    {
        return content.RootChildren().OfType<SiteSettings>().FirstOrDefault();
    }

    /// <summary>
    /// Home's children that are pages and aren't hidden from navigation.
    /// Every page type has the Visibility composition; SiteSettings doesn't.
    /// </summary>
    public static IEnumerable<IPublishedContent> TopNavigation(this IPublishedContent? content)
    {
        return content.RootChildren().Where(c => c is IVisibilityComposition { UmbracoNaviHide: false });
    }
}
