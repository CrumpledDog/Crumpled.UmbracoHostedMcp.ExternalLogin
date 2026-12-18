using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Api.Management.Security;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Security;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin;

internal sealed class HostedMcpExternalLoginCookieOptions(
    IOptionsMonitor<HostedMcpExternalLoginOptions> options,
    IConfiguration configuration,
    ILogger<HostedMcpExternalLoginCookieOptions> logger) : IPostConfigureOptions<CookieAuthenticationOptions>
{
    public void PostConfigure(string? name, CookieAuthenticationOptions cookieOptions)
    {
        if (name != Constants.Security.BackOfficeAuthenticationType)
        {
            return;
        }

        Func<RedirectContext<CookieAuthenticationOptions>, Task> previous = cookieOptions.Events.OnRedirectToLogin;

        cookieOptions.Events.OnRedirectToLogin = async context =>
        {
            HostedMcpExternalLoginOptions current = options.CurrentValue;

            if (!current.Enabled
                || !HostedMcpAuthorizeRequest.NeedsExternalLogin(context.Request, current.AuthorizePath, ResolveClientIds(current), current.ClientIdSuffix))
            {
                await previous(context);
                return;
            }

            IBackOfficeExternalLoginProviders providers = context.HttpContext.RequestServices.GetRequiredService<IBackOfficeExternalLoginProviders>();
            BackOfficeExternaLoginProviderScheme[] registered = (await providers.GetBackOfficeProvidersAsync()).ToArray();
            string[] schemes = registered.Select(p => p.ExternalLoginProvider.AuthenticationType).ToArray();

            ProviderSelection selection = ExternalLoginProviderSelector.Select(schemes, current);

            if (selection.Scheme is not null)
            {
                context.Response.Redirect(HostedMcpAuthorizeRequest.BuildRedirect(context.Request, selection.Scheme));
                return;
            }

            if (selection.Choices.Count > 0)
            {
                (string Href, string Label)[] choices = selection.Choices
                    .Select(scheme => (
                        HostedMcpAuthorizeRequest.BuildRedirect(context.Request, scheme),
                        registered.First(p => p.ExternalLoginProvider.AuthenticationType == scheme).AuthenticationScheme.DisplayName ?? scheme))
                    .ToArray();

                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "text/html; charset=utf-8";
                context.Response.Headers.CacheControl = "no-store";
                await context.Response.WriteAsync(ProviderChooserPage.Render(choices, context.HttpContext.RequestServices.GetService<ICspNonceService>()?.GetNonce()));
                return;
            }

            logger.LogWarning(
                "Hosted MCP sign-in: no backoffice external login provider to use from {Registered}; set {Section}:{Setting}. Using the default login page",
                schemes,
                HostedMcpExternalLoginOptions.SectionName,
                nameof(HostedMcpExternalLoginOptions.ProviderScheme));
            await previous(context);
        };
    }

    private string[] ResolveClientIds(HostedMcpExternalLoginOptions current) =>
        current.ClientIds.Length > 0
            ? current.ClientIds
            : configuration.GetSection("HostedMcp:Clients").GetChildren()
                .Select(c => c["ClientId"])
                .OfType<string>()
                .Where(id => id.Length > 0)
                .ToArray();
}
