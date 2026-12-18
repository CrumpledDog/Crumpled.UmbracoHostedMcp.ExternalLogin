using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin.Composers
{
    // Starting point: register this package's services here. Umbraco discovers composers automatically, so
    // installing the package is enough - there is nothing for the site to call. Replace or delete this sample.
    public class CrumpledUmbracoHostedMcpExternalLoginComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // builder.Services.AddScoped<IMyService, MyService>();
        }
    }
}
