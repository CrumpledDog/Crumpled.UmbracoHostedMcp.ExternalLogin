using Crumpled.UmbracoHostedMcp.ExternalLogin;
using Microsoft.AspNetCore.Http;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin.Tests;

public class HostedMcpAuthorizeRequestTests
{
    private const string AuthorizePath = "/umbraco/management/api/v1/security/back-office/authorize";
    private static readonly string[] Clients = ["mcp-client-a", "mcp-client-b"];

    private static HttpRequest Request(
        string path = AuthorizePath,
        string query = "?client_id=mcp-client-a&state=xyz",
        string method = "GET",
        string accept = "text/html,application/xhtml+xml")
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query);
        context.Request.Headers.Accept = accept;
        return context.Request;
    }

    [Fact]
    public void A_browser_navigation_from_a_known_client_needs_external_login()
    {
        Assert.True(HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(), AuthorizePath, Clients));
    }

    [Fact]
    public void Every_configured_client_is_recognised()
    {
        Assert.True(HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(query: "?client_id=mcp-client-b"), AuthorizePath, Clients));
    }

    [Fact]
    public void The_path_match_ignores_case()
    {
        Assert.True(HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(path: AuthorizePath.ToUpperInvariant()), AuthorizePath, Clients));
    }

    [Theory]
    [InlineData("?client_id=umbraco-back-office")]
    [InlineData("?client_id=MCP-CLIENT-A")]
    [InlineData("?client_id=")]
    [InlineData("?state=xyz")]
    [InlineData("")]
    public void Other_or_missing_clients_are_left_alone(string query)
    {
        Assert.False(HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(query: query), AuthorizePath, Clients));
    }

    [Fact]
    public void A_request_that_already_names_a_provider_is_left_alone()
    {
        Assert.False(HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(query: "?client_id=mcp-client-a&identity_provider=Umbraco.Okta"), AuthorizePath, Clients));
    }

    [Fact]
    public void Other_paths_are_left_alone()
    {
        Assert.False(HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(path: "/umbraco/management/api/v1/user/current"), AuthorizePath, Clients));
    }

    [Fact]
    public void Non_navigation_requests_are_left_alone()
    {
        Assert.False(HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(method: "POST"), AuthorizePath, Clients));
        Assert.False(HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(accept: "application/json"), AuthorizePath, Clients));
    }

    [Fact]
    public void No_configured_clients_means_nothing_is_redirected()
    {
        Assert.False(HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(), AuthorizePath, []));
    }

    [Theory]
    [InlineData("?client_id=acme-editor-mcp-hosted", true)]
    [InlineData("?client_id=acme-forms-mcp-hosted", true)]
    [InlineData("?client_id=umbraco-back-office", false)]
    [InlineData("?client_id=mcp-hosted-acme", false)]
    public void Without_a_client_list_a_client_id_ending_with_the_suffix_is_a_hosted_client(string query, bool expected)
    {
        Assert.Equal(expected, HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(query: query), AuthorizePath, [], "-mcp-hosted"));
    }

    [Fact]
    public void The_suffix_is_ignored_when_a_client_list_is_given()
    {
        Assert.False(HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(query: "?client_id=acme-editor-mcp-hosted"), AuthorizePath, Clients, "-mcp-hosted"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void An_empty_suffix_turns_the_fallback_off(string? suffix)
    {
        Assert.False(HostedMcpAuthorizeRequest.NeedsExternalLogin(Request(query: "?client_id=acme-editor-mcp-hosted"), AuthorizePath, [], suffix));
    }

    [Fact]
    public void The_redirect_keeps_the_original_query_and_adds_the_provider()
    {
        string redirect = HostedMcpAuthorizeRequest.BuildRedirect(Request(), "Umbraco.MicrosoftAccount");

        Assert.Equal(AuthorizePath + "?client_id=mcp-client-a&state=xyz&identity_provider=Umbraco.MicrosoftAccount", redirect);
    }

    [Fact]
    public void The_redirect_keeps_the_path_base()
    {
        HttpRequest request = Request();
        request.PathBase = "/site";

        Assert.StartsWith("/site" + AuthorizePath + "?", HostedMcpAuthorizeRequest.BuildRedirect(request, "Umbraco.Okta"));
    }
}
