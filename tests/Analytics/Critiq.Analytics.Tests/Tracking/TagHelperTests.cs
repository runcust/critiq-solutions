using Critiq.Analytics.Tracking;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Critiq.Analytics.Tests.Tracking;

public class TagHelperTests
{
    private static string Render(CritiqAnalyticsOptions options, Action<CritiqAnalyticsTagHelper>? configure = null)
    {
        var helper = new CritiqAnalyticsTagHelper(Options.Create(options));
        configure?.Invoke(helper);
        var context = new TagHelperContext([], new Dictionary<object, object>(), "id");
        var output = new TagHelperOutput("critiq-analytics", [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        helper.Process(context, output);
        return output.IsContentModified ? output.Content.GetContent() : string.Empty;
    }

    [Fact]
    public void Renders_a_single_external_script_with_no_inline_javascript()
    {
        var html = Render(new CritiqAnalyticsOptions { SiteId = 3, TrackerUrl = "https://analytics.critiqsolutions.com" });

        Assert.StartsWith($"<script src=\"{CritiqAnalyticsTagHelper.ScriptPath}\" defer", html, StringComparison.Ordinal);
        Assert.Contains("data-tracker-url=\"https://analytics.critiqsolutions.com/\"", html, StringComparison.Ordinal);
        Assert.Contains("data-site-id=\"3\"", html, StringComparison.Ordinal);
        Assert.EndsWith("></script>", html, StringComparison.Ordinal);
        Assert.Equal(1, html.Split("<script").Length - 1);
    }

    [Fact]
    public void Defaults_are_cookieless_and_respect_dnt_so_no_override_attributes()
    {
        var html = Render(new CritiqAnalyticsOptions { SiteId = 1 });
        Assert.DoesNotContain("data-cookies", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-dnt", html, StringComparison.Ordinal);

        var withCookies = Render(new CritiqAnalyticsOptions { SiteId = 1, Cookieless = false, RespectDoNotTrack = false });
        Assert.Contains("data-cookies=\"true\"", withCookies, StringComparison.Ordinal);
        Assert.Contains("data-dnt=\"false\"", withCookies, StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_renders_when_disabled_or_without_a_site_id()
    {
        Assert.Equal(string.Empty, Render(new CritiqAnalyticsOptions { SiteId = 3, Enabled = false }));
        Assert.Equal(string.Empty, Render(new CritiqAnalyticsOptions()));
    }

    [Fact]
    public void Attribute_values_are_encoded()
    {
        var html = Render(new CritiqAnalyticsOptions { SiteId = 1 }, h =>
        {
            h.Nonce = "abc\"123";
            h.TrackerUrl = "https://x.example/\"><script>";
        });

        Assert.Contains("nonce=\"abc&quot;123\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("\"><script>", html, StringComparison.Ordinal);
    }
}
