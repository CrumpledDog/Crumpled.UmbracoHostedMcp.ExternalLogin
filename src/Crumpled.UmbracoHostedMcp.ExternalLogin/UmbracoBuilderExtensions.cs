using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.DependencyInjection;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin;

public static class UmbracoBuilderExtensions
{
    /// <summary>
    /// Sends hosted MCP OAuth sign-in to a backoffice external login provider, or to a chooser when several
    /// are registered. Installing the package registers this through a composer, so a site only calls it
    /// when it has turned composer discovery off.
    /// </summary>
    public static IUmbracoBuilder AddCrumpledUmbracoHostedMcpExternalLogin(this IUmbracoBuilder builder)
    {
        builder.Services.AddHostedMcpExternalLogin();
        return builder;
    }
}
