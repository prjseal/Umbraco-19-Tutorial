using CleanBean.Site.Services;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace CleanBean.Site.Composing;

/// <summary>Registers the site search service used by the Search page.</summary>
public class SiteSearchComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.Services.AddScoped<ISiteSearchService, SiteSearchService>();
}
