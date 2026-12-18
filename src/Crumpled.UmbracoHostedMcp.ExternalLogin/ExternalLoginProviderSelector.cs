namespace Crumpled.UmbracoHostedMcp.ExternalLogin;

/// <summary>The outcome of choosing a provider: one scheme, a set for the user to pick from, or neither.</summary>
internal readonly record struct ProviderSelection(string? Scheme, IReadOnlyList<string> Choices)
{
    public static ProviderSelection None { get; } = new(null, []);

    public static ProviderSelection Single(string scheme) => new(scheme, []);

    public static ProviderSelection Choose(IReadOnlyList<string> schemes) => new(null, schemes);
}

internal static class ExternalLoginProviderSelector
{
    /// <summary>
    /// Decides where to send the user. An explicit scheme wins, then the first registered preferred
    /// scheme, then the only registered provider. When several providers are registered and none is
    /// preferred, the user chooses. A configured scheme that is not registered, or no registered
    /// providers, selects nothing.
    /// </summary>
    public static ProviderSelection Select(IReadOnlyList<string> registeredSchemes, HostedMcpExternalLoginOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.ProviderScheme))
        {
            string? explicitMatch = Find(registeredSchemes, options.ProviderScheme);
            return explicitMatch is null ? ProviderSelection.None : ProviderSelection.Single(explicitMatch);
        }

        foreach (string preferred in options.PreferredProviderSchemes)
        {
            string? match = Find(registeredSchemes, preferred);
            if (match is not null)
            {
                return ProviderSelection.Single(match);
            }
        }

        return registeredSchemes.Count switch
        {
            0 => ProviderSelection.None,
            1 => ProviderSelection.Single(registeredSchemes[0]),
            _ => ProviderSelection.Choose(registeredSchemes),
        };
    }

    private static string? Find(IReadOnlyList<string> registeredSchemes, string scheme) =>
        registeredSchemes.FirstOrDefault(s => string.Equals(s, scheme, StringComparison.OrdinalIgnoreCase));
}
