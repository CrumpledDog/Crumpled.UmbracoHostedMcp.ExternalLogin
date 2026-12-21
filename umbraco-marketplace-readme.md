# Crumpled.UmbracoHostedMcp.ExternalLogin

![](https://raw.githubusercontent.com/CrumpledDog/Crumpled.UmbracoHostedMcp.ExternalLogin/develop/v1/icons/icon.png)

[![Build](https://github.com/CrumpledDog/Crumpled.UmbracoHostedMcp.ExternalLogin/actions/workflows/ci.yml/badge.svg?branch=develop/v1)](https://github.com/CrumpledDog/Crumpled.UmbracoHostedMcp.ExternalLogin/actions/workflows/ci.yml) [![NuGet](https://img.shields.io/nuget/vpre/Crumpled.UmbracoHostedMcp.ExternalLogin.svg)](https://www.nuget.org/packages/Crumpled.UmbracoHostedMcp.ExternalLogin) [![Downloads](https://img.shields.io/nuget/dt/Crumpled.UmbracoHostedMcp.ExternalLogin.svg)](https://www.nuget.org/packages/Crumpled.UmbracoHostedMcp.ExternalLogin)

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

If the site restricts front-end access (for example with a lockdown middleware or a maintenance page), every provider's callback must be let through, or the sign-in is blocked after the provider signs the user in. External login callbacks use paths such as `/umbraco-signin-oidc` (Umbraco ID) and `/umbraco-signin-oidc-<provider>`. A lockdown exclusion that matches whole path segments does not cover the `-<provider>` suffix, so list each path, or use a prefix match such as `/umbraco-signin*` if your lockdown supports one.

## Sites behind Cloudflare

This applies when you host the hosted MCP Workers yourself, or when the backoffice sits behind your own Cloudflare account. On Umbraco Cloud the Workers belong to Umbraco, so you only need it if your own Cloudflare account fronts the site.

This package only changes the sign-in step. Everything after it crosses Cloudflare too, and rules written for website visitors can stop it working even though sign-in succeeded.

### Three kinds of traffic

| Who | What it calls | Where it comes from |
|---|---|---|
| The person's browser | The provider's sign-in, the Worker's `/authorize` and `/callback` pages, the backoffice login | Their own machine |
| The MCP client: Claude Code, or a cloud connector such as Claude.ai | The Worker's `/mcp`, `/token`, `/register` and `/.well-known/*` | Their machine, or the connector's own servers |
| The Worker | The backoffice Management API: the token exchange, then every tool call | Cloudflare's network, with no user agent |

### What goes wrong

- **Every tool fails after a good sign-in, with "not found".** The Worker's calls to the backoffice hit a rule that restricts the backoffice to an office or VPN address. Cloudflare logs a block from a Cloudflare address with an empty user agent. The blocked response's body comes back through the Worker as the error.
- **The MCP client gets a "Just a moment..." page instead of a response.** Super Bot Fight Mode challenges automated clients, including Claude Code, and may challenge cloud connectors too. The response is a 403 with `cf-mitigated: challenge`. An address that your allow rules skip never sees this, so it can go unnoticed for a long time.
- **Anyone can read the Worker's landing page.** The upstream Worker serves a page at `/` that names the backoffice address and the Worker's exact version. Internet scanners request it.

### Example rules

The examples use `cms.example.com` for the backoffice, `mcp-editor.example.com` and its siblings for the Workers, and `203.0.113.10` for the office or VPN address. If you are at your plan's limit on custom rules, extend the rules you already have with `or` instead of adding new ones. **Give each rule its complete expression.** Pasting only the new clause over an existing expression silently removes the old one.

**1. A skip rule, above the rule that blocks.** Its action is Skip, for the remaining custom rules and for Super Bot Fight Mode. It has two clauses: the first lets the Worker call the backoffice, the second lets MCP clients reach the Worker's machine endpoints.

```
(http.host in {"cms.example.com"} and cf.worker.upstream_zone ne "" and (starts_with(http.request.uri.path, "/umbraco/management/api/") or starts_with(http.request.uri.path, "/umbraco/forms/management/api/") or starts_with(http.request.uri.path, "/umbraco/engage/management/api/"))) or (http.host in {"mcp-editor.example.com" "mcp-engage.example.com" "mcp-forms.example.com"} and (http.request.uri.path in {"/mcp" "/token" "/register"} or starts_with(http.request.uri.path, "/.well-known/")))
```

Use the Management API prefix of each add-on package you connect a server for. Read them from your own Cloudflare request log. In our testing every path the Workers called sat under one of three prefixes.

**2. A block rule for the restriction you already have, with one added clause** that hides the Worker's landing page:

```
(http.host in {"cms.example.com"} and ip.src ne 203.0.113.10) or (http.host in {"mcp-editor.example.com" "mcp-engage.example.com" "mcp-forms.example.com"} and http.request.uri.path eq "/" and http.request.method in {"GET" "HEAD"})
```

Do not make the landing-page match depend on the `Accept` header. A match on `text/html` only hides it from browsers, and scripts and AI fetchers still read it.

### Choose who can use the hosted servers

**Cloud connectors allowed (the rules above).** Signing in still needs the VPN, because the backoffice is behind it. Once someone has signed in, the connector calls the Worker from the connector's own servers, with no VPN, until the token expires. Hosted MCP's defaults are one hour for the access token and eight for the refresh token, set under `HostedMcp:AccessTokenLifetime` and `HostedMcp:RefreshTokenLifetime`. `/register` accepts any client, which MCP clients expect, but registering gives no access without a sign-in. These rules are tested with Claude Code. A cloud connector's calls come from its vendor's servers and have not been tested against them.

**VPN only.** Add the Worker hosts to the host list of the restriction rule and drop the landing-page clause. Everything on those hosts is then "Not found" outside the VPN. Cloud connectors stop working, because their calls come from the vendor's servers, and so does a deploy health check that expects a 401 or a challenge from `/mcp`: accept the 404 instead. Only a client running on a VPN-connected machine, such as Claude Code, can use the servers. Keep the first clause of the skip rule, or the Worker's own calls to the backoffice are blocked.

### Testing

Test from outside the allowed address. An allow rule for your office or VPN address, which most sites have above the block, skips every later rule for you, so a test from inside it shows nothing. Switch the VPN off, then check:

- `GET /` on a Worker host, with `Accept: text/html` and without it, returns a plain 404.
- `POST /mcp` returns 401, and `/.well-known/oauth-authorization-server` returns 200. A 403 "Just a moment..." means the skip rule's second clause is not matching.
- The backoffice host still returns 404.
- A real tool call through an MCP client succeeds. "Not found" means the Worker's calls to the backoffice are blocked, so check the first clause. Cloudflare takes a few seconds to apply a saved rule, and a call made at that moment can fail with a connection reset. Try it again.
- The security events show a skip for the Worker's calls and no blocks.

### Other notes

- **`cf.worker.upstream_zone ne ""` matches a Worker from any Cloudflare account,** not only yours. The Management API token still protects those paths, but the network restriction does not, so keep the paths as narrow as the examples and skip only what blocks. Comparing the field with your own zone's name did not match in our testing, so test any narrower value before relying on it.
- **Do not match on the Worker's IP address or on Cloudflare's network number.** The address varies by location and over time, and a network match lets in every Worker on every account.
- **A CI step that probes `/mcp`** can get the bot challenge. Treat a 403 with `cf-mitigated: challenge` as "reachable", and do not wait for a longer window.
- **Restrict your Cloudflare API token to your office or VPN address.** You then need to be on it to read rules or events, which is a good limit.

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

See [CONTRIBUTING.md](https://github.com/CrumpledDog/Crumpled.UmbracoHostedMcp.ExternalLogin/blob/HEAD/CONTRIBUTING.md) for the branching strategy and formatting requirements.

## License

[MIT](https://github.com/CrumpledDog/Crumpled.UmbracoHostedMcp.ExternalLogin/blob/HEAD/LICENSE)
