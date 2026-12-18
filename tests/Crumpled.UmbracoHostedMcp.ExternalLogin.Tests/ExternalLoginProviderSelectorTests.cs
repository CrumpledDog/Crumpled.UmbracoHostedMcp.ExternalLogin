
namespace Crumpled.UmbracoHostedMcp.ExternalLogin.Tests;

public class ExternalLoginProviderSelectorTests
{
    private static readonly string[] Several = ["Umbraco.MicrosoftAccount", "Umbraco.Okta"];

    private static ProviderSelection Select(string[] registered, HostedMcpExternalLoginOptions? options = null) =>
        ExternalLoginProviderSelector.Select(registered, options ?? new());

    [Fact]
    public void A_single_registered_provider_of_any_type_is_used()
    {
        ProviderSelection selection = Select(["Umbraco.Okta"]);

        Assert.Equal("Umbraco.Okta", selection.Scheme);
        Assert.Empty(selection.Choices);
    }

    [Fact]
    public void Several_providers_with_no_preference_leave_the_choice_to_the_user()
    {
        ProviderSelection selection = Select(Several);

        Assert.Null(selection.Scheme);
        Assert.Equal(Several, selection.Choices);
    }

    [Fact]
    public void No_providers_select_nothing()
    {
        ProviderSelection selection = Select([]);

        Assert.Null(selection.Scheme);
        Assert.Empty(selection.Choices);
    }

    [Fact]
    public void An_explicit_scheme_wins_and_skips_the_choice()
    {
        var options = new HostedMcpExternalLoginOptions { ProviderScheme = "Umbraco.Okta" };

        Assert.Equal("Umbraco.Okta", Select(Several, options).Scheme);
    }

    [Fact]
    public void An_explicit_scheme_that_is_not_registered_selects_nothing_rather_than_another_provider()
    {
        var options = new HostedMcpExternalLoginOptions { ProviderScheme = "Umbraco.Okta" };

        ProviderSelection selection = Select(["Umbraco.MicrosoftAccount"], options);

        Assert.Null(selection.Scheme);
        Assert.Empty(selection.Choices);
    }

    [Fact]
    public void An_explicit_scheme_is_matched_ignoring_case_and_returns_the_registered_spelling()
    {
        var options = new HostedMcpExternalLoginOptions { ProviderScheme = "umbraco.okta" };

        Assert.Equal("Umbraco.Okta", Select(Several, options).Scheme);
    }

    [Fact]
    public void The_first_registered_preferred_scheme_is_used()
    {
        var options = new HostedMcpExternalLoginOptions { PreferredProviderSchemes = ["Umbraco.Missing", "Umbraco.Okta", "Umbraco.MicrosoftAccount"] };

        Assert.Equal("Umbraco.Okta", Select(Several, options).Scheme);
    }

    [Fact]
    public void Preferences_that_are_not_registered_fall_back_to_the_only_provider_or_the_choice()
    {
        var options = new HostedMcpExternalLoginOptions { PreferredProviderSchemes = ["Umbraco.Missing"] };

        Assert.Equal("Umbraco.Okta", Select(["Umbraco.Okta"], options).Scheme);
        Assert.Equal(Several, Select(Several, options).Choices);
    }
}
