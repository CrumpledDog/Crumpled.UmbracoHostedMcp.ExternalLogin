using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Umbraco.Cms.Api.Management.Security;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Security;
using Umbraco.Mcp.HostedAuth;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin.Tests;

public class ExternalLoginCookieOptionsTests
{
    private const string AuthorizePath = "/umbraco/management/api/v1/security/back-office/authorize";
    private const string Client = "mcp-client-a";

    private sealed record Outcome(HttpContext Http, bool PreviousRan, string Body);

    private static HostedMcpOptions SelfHosted(params string[] clientIds) => new()
    {
        Mode = HostedMcpMode.SelfHosted,
        Clients = clientIds.Select(id => new SelfHostedClientOptions { ClientId = id, Origins = ["https://mcp.example.com"] }).ToList(),
    };

    private static BackOfficeExternaLoginProviderScheme Provider(string scheme, string displayName) => new(
        new BackOfficeExternalLoginProvider(scheme, OptionsFor(scheme)),
        new AuthenticationScheme(scheme, displayName, typeof(CookieAuthenticationHandler)));

    private static IOptionsMonitor<BackOfficeExternalLoginProviderOptions> OptionsFor(string scheme)
    {
        IOptionsMonitor<BackOfficeExternalLoginProviderOptions> monitor = Substitute.For<IOptionsMonitor<BackOfficeExternalLoginProviderOptions>>();
        monitor.Get(scheme).Returns(new BackOfficeExternalLoginProviderOptions());
        return monitor;
    }

    private static async Task<Outcome> Run(
        HostedMcpExternalLoginOptions? external = null,
        HostedMcpOptions? hosted = null,
        string[]? schemes = null,
        string clientId = Client,
        string? nonce = null,
        string cookieName = Constants.Security.BackOfficeAuthenticationType)
    {
        external ??= new HostedMcpExternalLoginOptions();
        hosted ??= SelfHosted(Client);
        schemes ??= ["Umbraco.Only"];

        IBackOfficeExternalLoginProviders providers = Substitute.For<IBackOfficeExternalLoginProviders>();
        BackOfficeExternaLoginProviderScheme[] registered = schemes.Select(s => Provider(s, $"Sign in with {s}")).ToArray();
        providers.GetBackOfficeProvidersAsync().Returns(registered);

        var services = new ServiceCollection();
        services.AddSingleton(providers);
        if (nonce is not null)
        {
            ICspNonceService nonceService = Substitute.For<ICspNonceService>();
            nonceService.GetNonce().Returns(nonce);
            services.AddSingleton(nonceService);
        }

        var http = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        http.Request.Method = "GET";
        http.Request.Path = AuthorizePath;
        http.Request.QueryString = new QueryString($"?client_id={clientId}&state=xyz");
        http.Request.Headers.Accept = "text/html";
        http.Response.Body = new MemoryStream();

        IOptionsMonitor<HostedMcpExternalLoginOptions> monitor = Substitute.For<IOptionsMonitor<HostedMcpExternalLoginOptions>>();
        monitor.CurrentValue.Returns(external);
        IOptions<HostedMcpOptions> hostedOptions = Options.Create(hosted);
        var postConfigure = new HostedMcpExternalLoginCookieOptions(
            monitor,
            hostedOptions,
            new HostedMcpModeResolver(Substitute.For<IHostEnvironment>(), hostedOptions),
            NullLogger<HostedMcpExternalLoginCookieOptions>.Instance);

        bool previousRan = false;
        var cookieOptions = new CookieAuthenticationOptions
        {
            Events = new CookieAuthenticationEvents { OnRedirectToLogin = _ => { previousRan = true; return Task.CompletedTask; } },
        };

        postConfigure.PostConfigure(cookieName, cookieOptions);
        await cookieOptions.Events.OnRedirectToLogin(new RedirectContext<CookieAuthenticationOptions>(
            http,
            new AuthenticationScheme(cookieName, null, typeof(CookieAuthenticationHandler)),
            cookieOptions,
            new AuthenticationProperties(),
            "/umbraco/login"));

        http.Response.Body.Position = 0;
        return new Outcome(http, previousRan, await new StreamReader(http.Response.Body).ReadToEndAsync());
    }

    [Fact]
    public void Cookie_schemes_other_than_the_backoffice_are_left_alone()
    {
        Func<RedirectContext<CookieAuthenticationOptions>, Task> original = _ => Task.CompletedTask;
        var cookieOptions = new CookieAuthenticationOptions { Events = new CookieAuthenticationEvents { OnRedirectToLogin = original } };
        IOptions<HostedMcpOptions> hosted = Options.Create(SelfHosted(Client));

        new HostedMcpExternalLoginCookieOptions(
            Substitute.For<IOptionsMonitor<HostedMcpExternalLoginOptions>>(),
            hosted,
            new HostedMcpModeResolver(Substitute.For<IHostEnvironment>(), hosted),
            NullLogger<HostedMcpExternalLoginCookieOptions>.Instance).PostConfigure("SomeOtherCookie", cookieOptions);

        Assert.Same(original, cookieOptions.Events.OnRedirectToLogin);
    }

    [Fact]
    public async Task A_disabled_package_hands_over_to_the_previous_handler()
    {
        Outcome outcome = await Run(new HostedMcpExternalLoginOptions { Enabled = false });

        Assert.True(outcome.PreviousRan);
        Assert.NotEqual(StatusCodes.Status302Found, outcome.Http.Response.StatusCode);
    }

    [Fact]
    public async Task A_client_that_is_not_a_hosted_mcp_client_hands_over_to_the_previous_handler()
    {
        Outcome outcome = await Run(clientId: "some-other-client");

        Assert.True(outcome.PreviousRan);
        Assert.Empty(outcome.Body);
    }

    [Fact]
    public async Task One_provider_is_redirected_to_without_a_chooser_or_the_previous_handler()
    {
        Outcome outcome = await Run(schemes: ["Umbraco.Only"]);

        Assert.False(outcome.PreviousRan);
        Assert.Equal(StatusCodes.Status302Found, outcome.Http.Response.StatusCode);
        Assert.Contains("identity_provider=Umbraco.Only", outcome.Http.Response.Headers.Location.ToString());
        Assert.Empty(outcome.Body);
    }

    [Fact]
    public async Task A_preferred_provider_is_redirected_to_even_when_several_are_registered()
    {
        Outcome outcome = await Run(
            new HostedMcpExternalLoginOptions { PreferredProviderSchemes = ["Umbraco.B"] },
            schemes: ["Umbraco.A", "Umbraco.B"]);

        Assert.False(outcome.PreviousRan);
        Assert.Contains("identity_provider=Umbraco.B", outcome.Http.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task Several_providers_with_no_preference_show_the_chooser()
    {
        Outcome outcome = await Run(schemes: ["Umbraco.A", "Umbraco.B"], nonce: "abc123");

        Assert.False(outcome.PreviousRan);
        Assert.Equal(StatusCodes.Status200OK, outcome.Http.Response.StatusCode);
        Assert.StartsWith("text/html", outcome.Http.Response.ContentType);
        Assert.Equal("no-store", outcome.Http.Response.Headers.CacheControl.ToString());
        Assert.Contains("Continue with Umbraco.A", outcome.Body);
        Assert.Contains("Continue with Umbraco.B", outcome.Body);
        Assert.Contains("identity_provider=Umbraco.A", outcome.Body);
        Assert.Contains("nonce=\"abc123\"", outcome.Body);
    }

    [Fact]
    public async Task No_registered_providers_hand_over_to_the_previous_handler()
    {
        Outcome outcome = await Run(schemes: []);

        Assert.True(outcome.PreviousRan);
        Assert.Empty(outcome.Body);
    }

    [Fact]
    public async Task An_explicit_provider_that_is_not_registered_hands_over_to_the_previous_handler()
    {
        Outcome outcome = await Run(new HostedMcpExternalLoginOptions { ProviderScheme = "Umbraco.Missing" }, schemes: ["Umbraco.A", "Umbraco.B"]);

        Assert.True(outcome.PreviousRan);
        Assert.Empty(outcome.Body);
    }

    [Fact]
    public async Task Explicit_client_ids_take_precedence_over_the_hosted_mcp_clients()
    {
        var external = new HostedMcpExternalLoginOptions { ClientIds = ["explicit-client"] };

        Outcome listedByHostedMcp = await Run(external, SelfHosted(Client), clientId: Client);
        Outcome explicitlyListed = await Run(external, SelfHosted(Client), clientId: "explicit-client");

        Assert.True(listedByHostedMcp.PreviousRan);
        Assert.False(explicitlyListed.PreviousRan);
    }

    [Fact]
    public async Task Self_hosted_clients_come_from_the_hosted_mcp_package()
    {
        Outcome outcome = await Run(hosted: SelfHosted("client-one", "client-two"), clientId: "client-two");

        Assert.False(outcome.PreviousRan);
        Assert.Equal(StatusCodes.Status302Found, outcome.Http.Response.StatusCode);
    }

    [Fact]
    public async Task Cloud_clients_come_from_the_hosted_mcp_package_resolver_not_from_a_name_pattern()
    {
        HostedMcpOptions cloud = new() { Mode = HostedMcpMode.Cloud };
        string? resolved = HostedMcpClientResolver.Resolve(cloud, HostedMcpMode.Cloud).Select(c => c.ClientId).FirstOrDefault();
        Assert.False(string.IsNullOrEmpty(resolved));

        Outcome outcome = await Run(hosted: cloud, clientId: resolved!, external: new HostedMcpExternalLoginOptions { ClientIdSuffix = string.Empty });

        Assert.False(outcome.PreviousRan);
        Assert.Equal(StatusCodes.Status302Found, outcome.Http.Response.StatusCode);
    }

    [Fact]
    public async Task A_leftover_self_hosted_client_list_does_not_apply_in_cloud_mode()
    {
        HostedMcpOptions cloud = SelfHosted("legacy-client");
        cloud.Mode = HostedMcpMode.Cloud;

        Outcome outcome = await Run(hosted: cloud, clientId: "legacy-client", external: new HostedMcpExternalLoginOptions { ClientIdSuffix = string.Empty });

        Assert.True(outcome.PreviousRan);
    }
}
