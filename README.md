# Crumpled.UmbracoHostedMcp.ExternalLogin

Umbraco's hosted MCP servers sign people in through the backoffice. On Umbraco Cloud every sign-in is sent straight to Umbraco ID, and elsewhere it lands on the standalone login page, which only shows the local username and password form. This package sends the sign-in to a backoffice external login provider instead: straight there when only one is registered, or to a simple "Sign in" page listing the registered ones (Umbraco ID, Entra, Okta and so on) when there are several.

## When you need it

Use it when the default hosted MCP sign-in does not match how people log in to the backoffice:

| Site | Without this package | With it |
|---|---|---|
| One external login provider, not on Umbraco Cloud | The sign-in lands on the standalone login page, which only offers the local username and password form. | Goes straight to the provider. |
| One provider on Umbraco Cloud that is not Umbraco ID | Every sign-in is sent to Umbraco ID. | Goes straight to the provider. |
| Several providers | Cloud sends everyone to Umbraco ID; elsewhere the standalone login page. | A "Sign in" page lists them and the user picks one, or a configured provider is used. |
| Umbraco ID only on Cloud, or local username and password only | Works. | Not needed. |

With one provider registered there is nothing to choose, so the user is never shown the chooser. Several providers can be two of the same kind, such as two Entra profiles, as well as different kinds.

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

The chooser only appears when several providers are registered and neither `ProviderScheme` nor a registered `PreferredProviderSchemes` entry applies. Set one of those to send everyone to a single provider without a choice. Scheme names are matched case-insensitively. When a warning says no provider could be chosen, it lists the registered schemes to copy from.

## How it works

The package wraps the backoffice sign-in redirect. For a browser request to the authorize endpoint from a hosted MCP client that has not yet chosen a provider:

1. An explicit `ProviderScheme` wins; otherwise the first registered `PreferredProviderSchemes` entry; otherwise the only registered provider. The user is sent to it by adding `identity_provider=<scheme>` to the authorize request.
2. When several providers are registered and none is preferred, the user sees a "Sign in" page listing them, using the names Umbraco shows on the backoffice login buttons, and continues with the one they pick.
3. If no provider can be used (none registered, or `ProviderScheme` names one that is not), a warning is logged and Umbraco's default login page is used.

Requests from any other client, and the normal backoffice login, are unchanged.

### Several providers

Every backoffice login provider Umbraco has registered gets one button, whatever its type, labelled with the name Umbraco shows on its backoffice login button ("Continue with Entra"). Each provider has its own scheme and callback path, so:

- Each provider's callback URL must be registered with that provider (for example in its Entra app registration).
- Give each provider a distinct display name, or the buttons will look the same. Providers of the same kind, such as two Entra profiles, are separate schemes and need separate names and callbacks.
- `ProviderScheme` and `PreferredProviderSchemes` take the provider's scheme name, not its display name.

### Umbraco Cloud

In Cloud mode `Umbraco.Mcp.HostedAuth` registers its clients itself, so there is no `HostedMcp:Clients` list; clients are recognised by the `-mcp-hosted` id suffix. It also adds `identity_provider=Umbraco.UmbracoId` to every MCP sign-in. This package's composer runs after the hosted auth composer so its redirect runs first and that one is never reached. The providers set up in the Cloud portal are registered by `Umbraco.Cloud.Cms` as backoffice external logins, so they all appear in the chooser.

### Front-end lockdown

If the site restricts front-end access (for example with the Crumpled Hosting Kit's front-end lockdown), every provider's callback must be let through, or the sign-in is blocked after the provider signs the user in. External login callbacks use paths such as `/umbraco-signin-oidc` (Umbraco ID) and `/umbraco-signin-oidc-<provider>`. A lockdown exclusion that matches whole path segments does not cover the `-<provider>` suffix, so list each path, or use a prefix match if the lockdown supports one.

## Limitations

- Umbraco 17 only (`1.x`). There is no Umbraco 19 line yet.
- It chooses a provider; it does not create or configure providers. They must already be registered as backoffice external logins.
- It does not change the normal backoffice login, which still shows every provider.
- Sign-out from a hosted MCP client can fail on some Umbraco 17 versions because Umbraco rejects the client's post-logout redirect. Signing out of the backoffice first avoids it.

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
