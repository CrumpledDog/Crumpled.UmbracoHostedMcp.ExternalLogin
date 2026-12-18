
namespace Crumpled.UmbracoHostedMcp.ExternalLogin.Tests;

public class ProviderChooserPageTests
{
    [Fact]
    public void Every_choice_is_listed_as_a_link_with_its_label()
    {
        string html = ProviderChooserPage.Render([("/a?identity_provider=One", "Provider one"), ("/a?identity_provider=Two", "Provider two")]);

        Assert.Contains("Continue with Provider one</a>", html);
        Assert.Contains("Continue with Provider two</a>", html);
        Assert.Equal(2, html.Split("<li>").Length - 1);
    }

    [Fact]
    public void Labels_and_links_are_html_encoded()
    {
        string html = ProviderChooserPage.Render([("/a?x=\"><script>alert(1)</script>", "<img src=x onerror=alert(1)>")]);

        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<img", html);
        Assert.Contains("&quot;", html);
    }

    [Fact]
    public void The_page_is_a_complete_document_that_search_engines_skip()
    {
        string html = ProviderChooserPage.Render([("/a", "A")]);

        Assert.StartsWith("<!DOCTYPE html>", html);
        Assert.Contains("name=\"robots\" content=\"noindex\"", html);
    }

    [Fact]
    public void The_style_element_carries_the_csp_nonce_when_one_is_given()
    {
        string html = ProviderChooserPage.Render([("/a", "A")], "abc123");

        Assert.Contains("<style nonce=\"abc123\">", html);
    }

    [Fact]
    public void The_style_element_has_no_nonce_attribute_without_one()
    {
        string html = ProviderChooserPage.Render([("/a", "A")]);

        Assert.Contains("<style>", html);
        Assert.DoesNotContain("nonce", html);
    }

    [Fact]
    public void A_nonce_is_html_encoded()
    {
        string html = ProviderChooserPage.Render([("/a", "A")], "\"><script>");

        Assert.DoesNotContain("<script>", html);
    }

    [Theory]
    [InlineData("Sign in with Example Okta", "Continue with Example Okta</a>")]
    [InlineData("sign in with Example Okta", "Continue with Example Okta</a>")]
    [InlineData("Example Entra ID", "Continue with Example Entra ID</a>")]
    [InlineData("Sign in with ", "Continue with Sign in with </a>")]
    public void A_leading_sign_in_with_is_not_repeated_in_the_button_label(string label, string expected)
    {
        string html = ProviderChooserPage.Render([("/a", label)]);

        Assert.Contains(expected, html);
    }
}
