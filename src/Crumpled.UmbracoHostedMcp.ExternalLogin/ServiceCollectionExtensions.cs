using Crumpled.UmbracoHostedMcp.ExternalLogin;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection.Extensions;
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

            services.TryAddEnumerable(ServiceDescriptor.Singleton<IPostConfigureOptions<CookieAuthenticationOptions>, HostedMcpExternalLoginCookieOptions>());
            return services;
        }

        private sealed class ConfigurationBoundMarker
        {
        }
    }
}
