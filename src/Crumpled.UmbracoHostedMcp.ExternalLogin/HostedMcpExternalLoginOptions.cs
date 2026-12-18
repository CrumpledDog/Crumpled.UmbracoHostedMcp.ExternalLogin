namespace Crumpled.UmbracoHostedMcp.ExternalLogin;

/// <summary>
/// Settings for sending hosted MCP OAuth sign-in to a backoffice external login provider.
/// Bound from <see cref="SectionName"/>.
/// </summary>
public sealed class HostedMcpExternalLoginOptions
{
    public const string SectionName = "Crumpled:UmbracoHostedMcpExternalLogin";

    /// <summary>Turns the redirect off, leaving Umbraco's default login page in place.</summary>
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
    /// OAuth client ids the redirect applies to. When empty, the client ids configured for the
    /// hosted MCP package (<c>HostedMcp:Clients</c>) are used, and when there are none,
    /// <see cref="ClientIdSuffix"/> decides.
    /// </summary>
    public string[] ClientIds { get; set; } = [];

    /// <summary>
    /// Used when no client ids are listed here or under <c>HostedMcp:Clients</c>, as on Umbraco Cloud
    /// where the hosted MCP package registers its clients itself: a client whose id ends with this
    /// value is treated as a hosted MCP client. Set it empty to turn the fallback off.
    /// </summary>
    public string ClientIdSuffix { get; set; } = "-mcp-hosted";

    /// <summary>The OAuth authorize endpoint of the backoffice.</summary>
    public string AuthorizePath { get; set; } = "/umbraco/management/api/v1/security/back-office/authorize";
}
