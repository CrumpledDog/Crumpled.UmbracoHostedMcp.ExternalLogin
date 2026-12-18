using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin.Tests;

public class ServiceCollectionExtensionsTests
{
    private static IOptions<HostedMcpExternalLoginOptions> Resolve(Action<IServiceCollection> register)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{HostedMcpExternalLoginOptions.SectionName}:PreferredProviderSchemes:0"] = "Umbraco.FromConfig",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        register(services);
        return services.BuildServiceProvider().GetRequiredService<IOptions<HostedMcpExternalLoginOptions>>();
    }

    [Fact]
    public void Registering_twice_binds_the_configuration_once()
    {
        IOptions<HostedMcpExternalLoginOptions> options = Resolve(services =>
        {
            services.AddHostedMcpExternalLogin();
            services.AddHostedMcpExternalLogin();
        });

        Assert.Equal(["Umbraco.FromConfig"], options.Value.PreferredProviderSchemes);
    }

    [Fact]
    public void A_callback_registered_before_the_automatic_registration_is_not_overwritten()
    {
        IOptions<HostedMcpExternalLoginOptions> options = Resolve(services =>
        {
            services.AddHostedMcpExternalLogin(o => o.ProviderScheme = "Umbraco.FromCallback");
            services.AddHostedMcpExternalLogin();
        });

        Assert.Equal("Umbraco.FromCallback", options.Value.ProviderScheme);
        Assert.Equal(["Umbraco.FromConfig"], options.Value.PreferredProviderSchemes);
    }

    [Fact]
    public void Every_explicit_callback_is_applied()
    {
        IOptions<HostedMcpExternalLoginOptions> options = Resolve(services =>
        {
            services.AddHostedMcpExternalLogin(o => o.ProviderScheme = "Umbraco.First");
            services.AddHostedMcpExternalLogin(o => o.ClientIdSuffix = "-custom");
        });

        Assert.Equal("Umbraco.First", options.Value.ProviderScheme);
        Assert.Equal("-custom", options.Value.ClientIdSuffix);
    }
}
