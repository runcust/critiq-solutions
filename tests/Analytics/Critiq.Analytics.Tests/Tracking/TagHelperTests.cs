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
    public void Cookieless_snippet_disables_cookies_before_the_first_pageview()
    {
        var html = Render(new CritiqAnalyticsOptions { SiteId = 3, TrackerUrl = "https://analytics.critiqsolutions.com" });

        Assert.Contains("_paq.push(['setSiteId', '3']);", html);
        Assert.Contains("\"https://analytics.critiqsolutions.com/\"", html);
        Assert.True(html.IndexOf("disableCookies", StringComparison.Ordinal) < html.IndexOf("trackPageView", StringComparison.Ordinal));
        Assert.Contains(CritiqAnalyticsTagHelper.EventScriptPath, html);
    }

    [Fact]
    public void Nothing_renders_when_disabled_or_without_a_site_id()
    {
        Assert.Equal(string.Empty, Render(new CritiqAnalyticsOptions { SiteId = 3, Enabled = false }));
        Assert.Equal(string.Empty, Render(new CritiqAnalyticsOptions()));
    }

    [Fact]
    public void Nonce_is_added_and_tracker_url_is_script_safe()
    {
        var html = Render(new CritiqAnalyticsOptions { SiteId = 1 }, h =>
        {
            h.Nonce = "abc\"123";
            h.TrackerUrl = "https://x.example/</script>";
        });

        Assert.Contains("nonce=\"abc&quot;123\"", html);
        Assert.DoesNotContain("</script>\"", html);
    }
}
