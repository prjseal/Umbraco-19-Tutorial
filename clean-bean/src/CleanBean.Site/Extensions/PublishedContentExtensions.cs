using System.Net;
using Microsoft.AspNetCore.Html;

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
}
