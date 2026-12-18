# Crumpled.UmbracoHostedMcp.ExternalLogin

TODO: one paragraph describing what this package does and why it exists.

<img src="icons/icon.png" width="120" height="120" alt="Crumpled.UmbracoHostedMcp.ExternalLogin">

## Installation

```bash
dotnet add package Crumpled.UmbracoHostedMcp.ExternalLogin
```

TODO: describe configuration, e.g.:

```json
{
  "Crumpled": {
    "UmbracoHostedMcpExternalLogin": {
      "Enabled": true
    }
  }
}
```

(keep `src/<PackageName>/appsettings-schema.<PackageName>.json` in step with this section - that file is the placeholder settings schema shipped in the package)

## How it works

TODO.

## Requirements

Each Umbraco major has its own package version line, so pick the one that matches your site:

| Package version | Umbraco CMS | Branch |
|---|---|---|
| `1.x` | 17 | `release/v1` |
| `2.x` | 19 | `release/v2` |

```bash
# Umbraco 17
dotnet add package Crumpled.UmbracoHostedMcp.ExternalLogin --version "1.*"

# Umbraco 19
dotnet add package Crumpled.UmbracoHostedMcp.ExternalLogin --version "2.*"
```

TODO: delete the `2.x` row (and the Umbraco 19 command) until a `develop/v2` line actually exists.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for the branching strategy and formatting requirements.

## License

[MIT](LICENSE)
