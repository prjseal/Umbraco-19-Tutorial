using System.Net;
using Microsoft.AspNetCore.Html;
using Umbraco.Cms.Core.Models.Blocks;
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

    /// <summary>The site's one Menu page: Home's first child of that type.</summary>
    public static MenuPage? MenuPage(this IPublishedContent? content)
    {
        return content.RootChildren().OfType<MenuPage>().FirstOrDefault();
    }

    /// <summary>
    /// Parses one of the Menu page's category Block Lists (FoodCategories /
    /// DrinksCategories, picked by <paramref name="categories"/>): each menuCategory block becomes its title plus the
    /// published Library MenuItem elements its Element Picker resolves to
    /// (deleted/unpublished picks drop out in the converter). Empty when the
    /// menu page or the property is missing.
    /// </summary>
    public static IReadOnlyList<(string Title, IReadOnlyList<IPublishedElement> Items)> MenuCategories(this IPublishedContent? content, Func<MenuPage, BlockListModel?> categories)
    {
        return content.MenuCategoryEntries(categories)
            .Select(category => (category.Title, category.Items))
            .ToList();
    }

    /// <summary>
    /// One of the Menu page's category Block Lists (FoodCategories or
    /// DrinksCategories, picked by <paramref name="categories"/>): each
    /// category's title, its heading's id on the Menu page ("heading-" and
    /// the first 8 characters of the block's key, as menuCategory.cshtml
    /// writes it), the block itself, and the menu items it picks.
    /// </summary>
    public static IReadOnlyList<(string Title, string AnchorId, IPublishedElement Block, IReadOnlyList<IPublishedElement> Items)> MenuCategoryEntries(this IPublishedContent? content, Func<MenuPage, BlockListModel?> categories)
    {
        var menuPage = content.MenuPage();
        var blocks = menuPage is null ? null : categories(menuPage);
        if (blocks is null)
        {
            return [];
        }

        return blocks
            .Select(block => (
                Title: (block.Content as MenuCategory)?.Title ?? string.Empty,
                AnchorId: "heading-" + block.ContentKey.ToString("N")[..8],
                Block: block.Content,
                Items: (IReadOnlyList<IPublishedElement>)((block.Content as MenuCategory)?.Items ?? []).ToList()))
            .ToList();
    }

    /// <summary>Home and every published page below it.</summary>
    public static IEnumerable<IPublishedContent> SitePages(this IPublishedContent? content)
    {
        var root = content?.Root();
        if (root is null)
        {
            yield break;
        }

        var pending = new Stack<IPublishedContent>([root]);
        while (pending.Count > 0)
        {
            var page = pending.Pop();
            yield return page;
            foreach (var child in page.Children() ?? [])
            {
                pending.Push(child);
            }
        }
    }

    /// <summary>The Menu page's drinks categories: what the usual order form offers.</summary>
    public static IReadOnlyList<(string Title, IReadOnlyList<IPublishedElement> Items)> DrinkCategories(this IPublishedContent? content)
    {
        return content.MenuCategories(menu => menu.DrinksCategories);
    }

    /// <summary>The drinks-menu MenuItem with the given element key, or null.</summary>
    public static IPublishedElement? FindDrink(this IPublishedContent? content, Guid key)
    {
        return content.DrinkCategories().SelectMany(c => c.Items).FirstOrDefault(item => item.Key == key);
    }
}
