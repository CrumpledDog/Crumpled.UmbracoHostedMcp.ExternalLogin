using Microsoft.AspNetCore.Authentication.Cookies;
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

    private sealed class OtherPackagesCookieOptions : IPostConfigureOptions<CookieAuthenticationOptions>
    {
        public void PostConfigure(string? name, CookieAuthenticationOptions options)
        {
        }
    }

    private static List<Type?> PostConfigurerOrder(IServiceCollection services) => services
        .Where(d => d.ServiceType == typeof(IPostConfigureOptions<CookieAuthenticationOptions>))
        .Select(d => d.ImplementationType)
        .ToList();

    [Fact]
    public void The_cookie_handler_is_registered_after_another_packages_even_when_registered_before_it()
    {
        // A site calling the extension before the composers run registers it first; the automatic registration
        // (after the hosted MCP package's composer) must move it to the end so it wraps, and runs ahead of, theirs.
        var services = new ServiceCollection();
        services.AddHostedMcpExternalLogin(o => o.ProviderScheme = "Umbraco.Explicit");
        services.AddSingleton<IPostConfigureOptions<CookieAuthenticationOptions>, OtherPackagesCookieOptions>();
        services.AddHostedMcpExternalLogin();

        List<Type?> order = PostConfigurerOrder(services);

        Assert.Equal(2, order.Count);
        Assert.Equal(typeof(OtherPackagesCookieOptions), order[0]);
        Assert.Equal("HostedMcpExternalLoginCookieOptions", order[1]?.Name);
    }

    [Fact]
    public void Registering_repeatedly_leaves_one_cookie_handler()
    {
        var services = new ServiceCollection();
        services.AddHostedMcpExternalLogin();
        services.AddHostedMcpExternalLogin();
        services.AddHostedMcpExternalLogin();

        Assert.Single(PostConfigurerOrder(services));
    }
}
