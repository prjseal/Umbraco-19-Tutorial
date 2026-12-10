using CleanBean.Site.Services;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace CleanBean.Site.Composing;

public class CafeServicesComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddSingleton<ContactService>();
        builder.Services.AddSingleton<OrderService>();
    }
}
