# Crumpled.UmbracoHostedMcp.ExternalLogin

Umbraco's hosted MCP servers sign people in through the backoffice. On Umbraco Cloud every sign-in is sent straight to Umbraco ID, and elsewhere it lands on the standalone login page, which only shows the local username and password form. This package sends the sign-in to a backoffice external login provider instead: straight there when only one is registered, or to a simple "Sign in" page listing the registered ones (Umbraco ID, Entra, Okta and so on) when there are several.

<img src="icons/icon.png" width="120" height="120" alt="Crumpled.UmbracoHostedMcp.ExternalLogin">

## Installation

```bash
dotnet add package Crumpled.UmbracoHostedMcp.ExternalLogin
```

Installing the package is enough: a composer registers it after `Umbraco.Mcp.HostedAuth`, which this package requires. With a single provider registered nothing else is needed. Settings live under `Crumpled:UmbracoHostedMcpExternalLogin`:

| Setting | Default | Purpose |
|---|---|---|
| `Enabled` | `true` | Set `false` to leave Umbraco's default login page in place. |
| `ProviderScheme` | none | Scheme of the provider to use, for example `Umbraco.MicrosoftAccount`. Wins over everything else. |
| `PreferredProviderSchemes` | none | Ordered schemes; the first registered one is used. For sites with several providers. |
| `ClientIds` | none | Client ids to act on. Empty means every `HostedMcp:Clients[*]:ClientId`, and when there are none, `ClientIdSuffix` decides. |
| `ClientIdSuffix` | `-mcp-hosted` | Used only when no client ids are listed anywhere (as on Umbraco Cloud): a client id ending with this is treated as a hosted MCP client. Empty turns the fallback off. |
| `AuthorizePath` | `/umbraco/management/api/v1/security/back-office/authorize` | The backoffice authorize endpoint. |

```json
{
  "Crumpled": {
    "UmbracoHostedMcpExternalLogin": {
      "PreferredProviderSchemes": [ "Umbraco.MicrosoftAccount", "Umbraco.Okta" ]
    }
  }
}
```

Environment variable form: `Crumpled__UmbracoHostedMcpExternalLogin__ProviderScheme`.

## How it works

The package wraps the backoffice sign-in redirect. For a browser request to the authorize endpoint from a hosted MCP client that has not yet chosen a provider:

1. An explicit `ProviderScheme` wins; otherwise the first registered `PreferredProviderSchemes` entry; otherwise the only registered provider. The user is sent to it by adding `identity_provider=<scheme>` to the authorize request.
2. When several providers are registered and none is preferred, the user sees a "Sign in" page listing them, using the names Umbraco shows on the backoffice login buttons, and continues with the one they pick.
3. If no provider can be used (none registered, or `ProviderScheme` names one that is not), a warning is logged and Umbraco's default login page is used.

Requests from any other client, and the normal backoffice login, are unchanged.

### Umbraco Cloud

In Cloud mode `Umbraco.Mcp.HostedAuth` registers its clients itself, so there is no `HostedMcp:Clients` list; clients are recognised by the `-mcp-hosted` id suffix. It also adds `identity_provider=Umbraco.UmbracoId` to every MCP sign-in. This package's composer runs after the hosted auth composer so its redirect runs first and that one is never reached. The providers set up in the Cloud portal are registered by `Umbraco.Cloud.Cms` as backoffice external logins, so they all appear in the chooser.

### Front-end lockdown

If the site restricts front-end access, each provider's callback (for example `/umbraco-signin-oidc-<provider>`) must be let through, or the sign-in is blocked after the provider.

## Requirements

Each Umbraco major has its own package version line, so pick the one that matches your site:

| Package version | Umbraco CMS | Branch |
|---|---|---|
| `1.x` | 17 | `release/v1` |

```bash
dotnet add package Crumpled.UmbracoHostedMcp.ExternalLogin --version "1.*"
```

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for the branching strategy and formatting requirements.

## License

[MIT](LICENSE)
