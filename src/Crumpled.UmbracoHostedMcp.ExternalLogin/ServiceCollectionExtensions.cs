using Crumpled.UmbracoHostedMcp.ExternalLogin;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;

namespace Microsoft.Extensions.DependencyInjection
{
    public static class HostedMcpExternalLoginServiceCollectionExtensions
    {
        /// <summary>
        /// Sends hosted MCP OAuth sign-in to a backoffice external login provider. Settings are read
        /// from <see cref="HostedMcpExternalLoginOptions.SectionName"/>.
        /// </summary>
        public static IServiceCollection AddHostedMcpExternalLogin(this IServiceCollection services, Action<HostedMcpExternalLoginOptions>? configure = null)
        {
            OptionsBuilder<HostedMcpExternalLoginOptions> options = services.AddOptions<HostedMcpExternalLoginOptions>();

            // Binding twice would apply the configuration over an earlier callback and append array entries again.
            if (!services.Any(descriptor => descriptor.ServiceType == typeof(ConfigurationBoundMarker)))
            {
                services.AddSingleton<ConfigurationBoundMarker>();
                options.BindConfiguration(HostedMcpExternalLoginOptions.SectionName);
            }

            if (configure is not null)
            {
                options.Configure(configure);
            }

            // Post-configurers run in registration order and the last one wraps the others, so this one must
            // come after the hosted MCP package's: otherwise its Cloud redirect to Umbraco ID runs first. Move
            // the registration to the end on every call, so a call made before the composers run still ends up last.
            ServiceDescriptor? existing = services.FirstOrDefault(descriptor =>
                descriptor.ServiceType == typeof(IPostConfigureOptions<CookieAuthenticationOptions>)
                && descriptor.ImplementationType == typeof(HostedMcpExternalLoginCookieOptions));
            if (existing is not null)
            {
                services.Remove(existing);
            }

            services.AddSingleton<IPostConfigureOptions<CookieAuthenticationOptions>, HostedMcpExternalLoginCookieOptions>();
            return services;
        }

        private sealed class ConfigurationBoundMarker
        {
        }
    }
}
