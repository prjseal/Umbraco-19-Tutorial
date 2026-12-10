using CleanBean.Site.Controllers.Cafe;
using Umbraco.Cms.Api.Common.OpenApi;
using Umbraco.Cms.Api.Management.OpenApi;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace CleanBean.Site.Composing;

/// <summary>
/// Gives the staff inbox API its own OpenAPI document (listed in the
/// backoffice's API docs as "Clean Bean Café API"), authenticated like the
/// rest of the backoffice.
/// </summary>
public class CafeInboxApiComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.AddBackOfficeOpenApiDocument(
            CafeInboxController.ApiName,
            document => document
                .WithTitle("Clean Bean Café API")
                .WithBackOfficeAuthentication()
                .WithJsonOptions(Umbraco.Cms.Core.Constants.JsonOptionsNames.BackOffice));
}
