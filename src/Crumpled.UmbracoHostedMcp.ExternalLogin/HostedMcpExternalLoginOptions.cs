namespace Crumpled.UmbracoHostedMcp.ExternalLogin;

/// <summary>
/// Settings for sending hosted MCP OAuth sign-in to a backoffice external login provider.
/// Bound from <see cref="SectionName"/>.
/// </summary>
public sealed class HostedMcpExternalLoginOptions
{
    public const string SectionName = "Crumpled:UmbracoHostedMcpExternalLogin";

    /// <summary>Turns the redirect off, so the sign-in behaves as it would without this package.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// The authentication scheme of the provider to use, as registered for the backoffice
    /// (for example <c>Umbraco.MicrosoftAccount</c>). Takes precedence over everything else.
    /// </summary>
    public string? ProviderScheme { get; set; }

    /// <summary>
    /// Provider schemes in order of preference. The first one that is registered is used.
    /// Use this when several providers are registered and one should win.
    /// </summary>
    public string[] PreferredProviderSchemes { get; set; } = [];

    /// <summary>
    /// OAuth client ids the redirect applies to. When empty, the clients the hosted MCP package
    /// resolves for the site are used (its <c>HostedMcp:Clients</c> list when self-hosted, its
    /// built-in and overridden client ids on Umbraco Cloud), and when that gives none,
    /// <see cref="ClientIdSuffix"/> decides.
    /// </summary>
    public string[] ClientIds { get; set; } = [];

    /// <summary>
    /// Last resort, used only when neither <see cref="ClientIds"/> nor the hosted MCP package yields
    /// any client id: a client whose id ends with this value is treated as a hosted MCP client.
    /// Set it empty to turn the fallback off.
    /// </summary>
    public string ClientIdSuffix { get; set; } = "-mcp-hosted";

    /// <summary>The OAuth authorize endpoint of the backoffice.</summary>
    public string AuthorizePath { get; set; } = "/umbraco/management/api/v1/security/back-office/authorize";
}
