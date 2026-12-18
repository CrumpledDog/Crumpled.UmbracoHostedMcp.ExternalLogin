using Crumpled.UmbracoHostedMcp.ExternalLogin.Composers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Umbraco.Cms.Core.DependencyInjection;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin.Tests;

public class CrumpledUmbracoHostedMcpExternalLoginComposerTests
{
    [Fact]
    public void Compose_RegistersWithoutError()
    {
        var builder = Substitute.For<IUmbracoBuilder>();
        builder.Services.Returns(new ServiceCollection());

        new CrumpledUmbracoHostedMcpExternalLoginComposer().Compose(builder);
    }
}
