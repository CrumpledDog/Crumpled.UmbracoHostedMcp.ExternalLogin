using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Mcp.HostedAuth;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin.Composers;

/// <summary>
/// Composed after the hosted MCP package so this package's sign-in redirect wraps its one and runs first.
/// Otherwise its Cloud-mode redirect sends every MCP sign-in straight to Umbraco ID.
/// </summary>
[ComposeAfter(typeof(HostedMcpComposer))]
public class CrumpledUmbracoHostedMcpExternalLoginComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) => builder.AddCrumpledUmbracoHostedMcpExternalLogin();
}
