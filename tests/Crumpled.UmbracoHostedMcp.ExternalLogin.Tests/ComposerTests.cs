using System.Reflection;
using Crumpled.UmbracoHostedMcp.ExternalLogin.Composers;
using Umbraco.Cms.Core.Composing;
using Umbraco.Mcp.HostedAuth;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin.Tests;

public class ComposerTests
{
    [Fact]
    public void The_composer_runs_after_the_hosted_mcp_composer()
    {
        // Its sign-in redirect has to wrap the hosted MCP package's one; otherwise that one wins and every
        // Cloud sign-in goes straight to Umbraco ID.
        ComposeAfterAttribute[] attributes = typeof(CrumpledUmbracoHostedMcpExternalLoginComposer)
            .GetCustomAttributes<ComposeAfterAttribute>()
            .ToArray();

        Assert.Contains(attributes, a => a.RequiredType == typeof(HostedMcpComposer));
    }
}
