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

Installing the package is enough: a composer registers it after `Umbraco.Mcp.HostedAuth`, which this package requires. If you call `AddHostedMcpExternalLogin(...)` yourself to set options in code, you can do it before or after the composers run: every call moves the package's sign-in handler to the end, so it always runs ahead of the hosted MCP package's own. With a single provider registered nothing else is needed. Settings live under `Crumpled:UmbracoHostedMcpExternalLogin`:

| Setting | Default | Purpose |
|---|---|---|
| `Enabled` | `true` | Set `false` to turn the redirect off, so the sign-in behaves as it would without this package. |
| `ProviderScheme` | none | Scheme of the provider to use, for example `Umbraco.MicrosoftAccount`. Wins over everything else. |
| `PreferredProviderSchemes` | none | Ordered schemes; the first registered one is used. For sites with several providers. |
| `ClientIds` | none | Client ids to act on. When empty, the clients `Umbraco.Mcp.HostedAuth` resolves for the site are used: its own `HostedMcp:Clients` list when self-hosted, and its built-in and overridden client ids on Umbraco Cloud. If that gives none, `ClientIdSuffix` decides. |
| `ClientIdSuffix` | `-mcp-hosted` | Last resort, used only when neither `ClientIds` nor the hosted MCP package yields any client id: a client id ending with this is treated as a hosted MCP client. Empty turns it off. |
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
3. If no provider can be used (none registered, or `ProviderScheme` names one that is not), a warning is logged and the sign-in carries on as it would without this package: to Umbraco ID on Umbraco Cloud, otherwise to the standalone login page.

Requests from any other client, and the normal backoffice login, are unchanged.

### Several providers

Every backoffice login provider Umbraco has registered gets one button, whatever its type, labelled with the name Umbraco shows on its backoffice login button ("Continue with Entra"). Each provider has its own scheme and callback path, so:

- Each provider's callback URL must be registered with that provider (for example in its Entra app registration).
- `ProviderScheme` and `PreferredProviderSchemes` take the provider's scheme name, not its display name.

**Two Entra profiles** (`Umbraco.Community.AzureSSO` with a `Profiles` array) are two providers. Per its own source, each profile registers its own scheme, `Umbraco.<profile Name>` (a single profile with no name is `Umbraco.MicrosoftAccount`), its own display name and its own callback paths. AzureSSO's configuration check requires every profile's `Name`, `DisplayName`, `Credentials:CallbackPath` and `Credentials:SignedOutCallbackPath` to be unique, so the chooser shows one button per profile with its own label. Set a `DisplayName` on each profile that tells people which tenant or account it is.

### Umbraco Cloud

In Cloud mode `Umbraco.Mcp.HostedAuth` registers its clients itself and ignores `HostedMcp:Clients`. This package asks the hosted MCP package which clients it has resolved for the site, including any client ids overridden in its `HostedMcp:Products` settings, so those are covered without listing them here. It also adds `identity_provider=Umbraco.UmbracoId` to every MCP sign-in. This package's composer runs after the hosted auth composer so its redirect runs first and that one is never reached. The providers set up in the Cloud portal are registered by `Umbraco.Cloud.Cms` as backoffice external logins, so they all appear in the chooser.

### Front-end lockdown

If the site restricts front-end access (for example with the Crumpled Hosting Kit's front-end lockdown), every provider's callback must be let through, or the sign-in is blocked after the provider signs the user in. External login callbacks use paths such as `/umbraco-signin-oidc` (Umbraco ID) and `/umbraco-signin-oidc-<provider>`. A lockdown exclusion that matches whole path segments does not cover the `-<provider>` suffix, so list each path, or use a prefix match if the lockdown supports one.

## Sites behind Cloudflare

This package only changes the sign-in step, which runs in the person's browser. A hosted MCP server then calls the site's backoffice from its own servers: when it exchanges the sign-in for a token, and on every tool call. If Cloudflare sits in front of the site, rules written for visitors can block those calls even though the sign-in itself worked.

**What it looks like**

- The provider sign-in and the consent screen both succeed, but every tool then fails, usually as an error or "not found" from the MCP server, or the connection closes.
- The Cloudflare security events for the site show blocks on `/umbraco/` paths (the Management API) coming from a Cloudflare address with an empty user agent, not from a person.
- A request replayed from a script gets a 403 "Just a moment..." page with a `cf-mitigated: challenge` header. That is Super Bot Fight Mode, not the site.
- The sign-in works for you but not for colleagues, or the reverse: a rule that only lets a VPN or office address in passes the browser step and blocks the server step.

**Fix**

Add a custom rule above the rule that blocks, with the action "Skip". Limit it to the backoffice host, to the API paths the hosted servers call, and to requests made by a Worker:

```
(http.host in {"cms.example.com"} and cf.worker.upstream_zone ne "" and starts_with(http.request.uri.path, "/umbraco/management/api/"))
```

**What this rule exposes**

Read this before adding it. `cf.worker.upstream_zone ne ""` only says that a Cloudflare Worker made the request. It does not say whose. The rule therefore lets a Worker from any Cloudflare account past your office or VPN restriction, and past Super Bot Fight Mode, on the paths it matches. The Management API still needs a valid backoffice token, so this is not an open door, but the network restriction no longer protects those paths. Reduce the exposure as far as you can:

- Match the narrowest set of paths that works: the Management API prefixes the hosted servers use. That is `/umbraco/management/api/` and the equivalent prefix of each add-on package you connect a hosted server for (a Forms server calls `/umbraco/forms/management/api/`, for example). Avoid matching all of `/umbraco/`, which includes the backoffice pages themselves.
- Skip only what blocks. If your Cloudflare plan lets the Skip action target specific rules, skip the one network restriction rule and Super Bot Fight Mode, not every remaining custom rule.
- Try matching your own zone. Comparing the field with our zone's name did not match when we tried it, and we do not know why, so test any narrower value before relying on it.
- Do not match on the Worker's IP address or on Cloudflare's network number. The address changes between locations and over time, and a network match is no narrower, since it also lets in every Worker on every account.
- If that exposure is not acceptable, keep the restriction. Hosted MCP servers then will not work for that site, because the Worker's calls cannot reach it.

Other things to know:

- Rules are evaluated in order, so put the skip rule above the one that blocks.
- A CI step that probes the MCP server over HTTPS can also get the bot challenge. Treat a 403 with `cf-mitigated: challenge` as "reachable" and do not wait for a longer window.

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
