using System.Text;
using System.Text.Encodings.Web;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin;

internal static class ProviderChooserPage
{
    private const string Styles = """
        :root{color-scheme:light dark;--bg:var(--uui-color-background,#f7f7f8);--card:var(--uui-color-surface,#fff);--text:var(--uui-color-text,#060606);--muted:var(--uui-color-text-alt,#68676b);--border:var(--uui-color-border,#d8d7d9);--btn:var(--uui-color-default,#283a97);--btn-hover:var(--uui-color-default-emphasis,#2d42ab);--btn-text:var(--uui-color-default-contrast,#fff);--focus:var(--uui-color-focus,#3879ff);--radius:var(--uui-border-radius,9px)}
        @media (prefers-color-scheme:dark){:root{--bg:var(--uui-color-background,#21262e);--card:var(--uui-color-surface,#2d333b);--text:var(--uui-color-text,#eeeeef);--muted:var(--uui-color-text-alt,#a3a6b3);--border:var(--uui-color-border,#434c56);--btn:var(--uui-color-default,#316dca);--btn-hover:var(--uui-color-default-emphasis,#5387d5);--btn-text:var(--uui-color-default-contrast,#eeeeef);--focus:var(--uui-color-focus,#316dca)}}
        *{box-sizing:border-box}
        body{margin:0;min-height:100vh;display:grid;place-items:center;padding:1.5rem;background:var(--bg);color:var(--text);font:15px/1.5 var(--uui-font-family,"Lato","Helvetica Neue",Helvetica,Arial,sans-serif)}
        main{width:100%;max-width:26rem;padding:2rem;background:var(--card);border:1px solid var(--border);border-radius:var(--radius);box-shadow:0 4px 24px rgba(0,0,0,.08)}
        h1{margin:0 0 .25rem;font-size:1.5rem;line-height:1.25}
        p{margin:0 0 1.5rem;color:var(--muted)}
        ul{list-style:none;margin:0;padding:0;display:grid;gap:.75rem}
        a{display:block;padding:.8rem 1rem;border-radius:var(--radius);background:var(--btn);color:var(--btn-text);font-weight:700;text-align:center;text-decoration:none;transition:background-color .15s}
        a:hover{background:var(--btn-hover)}
        a:focus-visible{outline:3px solid var(--focus);outline-offset:3px}
        @media (prefers-reduced-motion:reduce){a{transition:none}}
        """;

    public static string Render(IEnumerable<(string Href, string Label)> choices, string? cspNonce = null)
    {
        HtmlEncoder encoder = HtmlEncoder.Default;
        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\">")
            .Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">")
            .Append("<meta name=\"robots\" content=\"noindex\"><title>Sign in</title><style");

        if (!string.IsNullOrEmpty(cspNonce))
        {
            html.Append(" nonce=\"").Append(encoder.Encode(cspNonce)).Append('"');
        }

        html.Append('>').Append(Styles).Append("</style></head><body>")
            .Append("<main><h1>Sign in</h1><p>Choose how you sign in to Umbraco.</p><ul>");

        foreach ((string href, string label) in choices)
        {
            html.Append("<li><a href=\"").Append(encoder.Encode(href)).Append("\">")
                .Append("Continue with ").Append(encoder.Encode(StripSignInPrefix(label))).Append("</a></li>");
        }

        html.Append("</ul></main></body></html>");
        return html.ToString();
    }

    private static string StripSignInPrefix(string label)
    {
        const string Prefix = "Sign in with ";
        return label.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) && label.Length > Prefix.Length
            ? label[Prefix.Length..].TrimStart()
            : label;
    }
}
