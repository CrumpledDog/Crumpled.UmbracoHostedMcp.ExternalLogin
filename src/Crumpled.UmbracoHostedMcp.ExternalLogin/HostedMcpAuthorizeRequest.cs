using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin;

internal static class HostedMcpAuthorizeRequest
{
    public const string IdentityProviderParameter = "identity_provider";

    /// <summary>
    /// True for a browser navigation to the authorize endpoint made by one of the hosted MCP
    /// clients that has not yet chosen a provider. A client is one of <paramref name="clientIds"/>
    /// or, when that list is empty, any client id ending with <paramref name="clientIdSuffix"/>.
    /// </summary>
    public static bool NeedsExternalLogin(HttpRequest request, string authorizePath, IReadOnlyCollection<string> clientIds, string? clientIdSuffix = null)
    {
        if (!request.Path.StartsWithSegments(authorizePath, StringComparison.OrdinalIgnoreCase)
            || !HttpMethods.IsGet(request.Method)
            || !request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase)
            || request.Query.ContainsKey(IdentityProviderParameter))
        {
            return false;
        }

        string clientId = request.Query["client_id"].ToString();
        if (clientId.Length == 0)
        {
            return false;
        }

        return clientIds.Count > 0
            ? clientIds.Contains(clientId, StringComparer.Ordinal)
            : !string.IsNullOrEmpty(clientIdSuffix) && clientId.EndsWith(clientIdSuffix, StringComparison.Ordinal);
    }

    public static string BuildRedirect(HttpRequest request, string providerScheme) =>
        QueryHelpers.AddQueryString(request.PathBase + request.Path + request.QueryString, IdentityProviderParameter, providerScheme);
}
