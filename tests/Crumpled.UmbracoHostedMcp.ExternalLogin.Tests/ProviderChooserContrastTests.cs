using System.Text.RegularExpressions;

namespace Crumpled.UmbracoHostedMcp.ExternalLogin.Tests;

public class ProviderChooserContrastTests
{
    private static readonly string Html = ProviderChooserPage.Render([("/a", "Provider")]);

    // The fallback colours the page uses when no UUI theme variables are present.
    private static Dictionary<string, string> Palette(bool dark)
    {
        string css = Html;
        string block = dark
            ? Regex.Match(css, @"@media \(prefers-color-scheme:dark\)\{:root\{(?<v>[^}]*)\}\}").Groups["v"].Value
            : Regex.Match(css, @":root\{color-scheme:light dark;(?<v>[^}]*)\}").Groups["v"].Value;

        return Regex.Matches(block, @"--(?<name>[a-z-]+):var\(--uui-[a-z-]+,(?<hex>#[0-9a-fA-F]{3,6})\)")
            .ToDictionary(m => m.Groups["name"].Value, m => Expand(m.Groups["hex"].Value));
    }

    private static string Expand(string hex) =>
        hex.Length == 4 ? "#" + string.Concat(hex.Skip(1).Select(c => $"{c}{c}")) : hex;

    private static double Luminance(string hex)
    {
        double Channel(int start)
        {
            double c = Convert.ToInt32(hex.Substring(start, 2), 16) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(1)) + (0.7152 * Channel(3)) + (0.0722 * Channel(5));
    }

    private static double Contrast(string a, string b)
    {
        double la = Luminance(a), lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Button_labels_meet_the_normal_text_contrast_minimum_at_rest_and_on_hover(bool dark)
    {
        Dictionary<string, string> p = Palette(dark);

        Assert.True(Contrast(p["btn-text"], p["btn"]) >= 4.5, $"label on button was {Contrast(p["btn-text"], p["btn"]):0.00}:1");
        Assert.True(Contrast(p["btn-text"], p["btn-hover"]) >= 4.5, $"label on hovered button was {Contrast(p["btn-text"], p["btn-hover"]):0.00}:1");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_keyboard_focus_outline_is_visible_against_the_card_and_the_page(bool dark)
    {
        Dictionary<string, string> p = Palette(dark);

        Assert.True(Contrast(p["focus"], p["card"]) >= 3, $"focus outline on card was {Contrast(p["focus"], p["card"]):0.00}:1");
        Assert.True(Contrast(p["focus"], p["bg"]) >= 3, $"focus outline on page was {Contrast(p["focus"], p["bg"]):0.00}:1");
    }
}
