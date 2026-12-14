using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Critiq.Analytics.Tracking;

/// <summary>
/// Renders the Matomo tracking code plus critiq-track.js.
/// Place <c>&lt;critiq-analytics /&gt;</c> just before <c>&lt;/head&gt;</c> in your layout.
/// </summary>
[HtmlTargetElement("critiq-analytics", TagStructure = TagStructure.WithoutEndTag)]
public sealed class CritiqAnalyticsTagHelper(IOptions<CritiqAnalyticsOptions> options) : TagHelper
{
    internal const string EventScriptPath = "/_content/Critiq.Analytics.Tracking/critiq-track.js";

    private static readonly JsonSerializerOptions JsOptions = new() { Encoder = JavaScriptEncoder.Default };

    /// <summary>Overrides <see cref="CritiqAnalyticsOptions.SiteId"/>.</summary>
    public int? SiteId { get; set; }

    /// <summary>Overrides <see cref="CritiqAnalyticsOptions.TrackerUrl"/>.</summary>
    public string? TrackerUrl { get; set; }

    /// <summary>CSP nonce to put on the inline script, if the site uses a Content-Security-Policy.</summary>
    public string? Nonce { get; set; }

    /// <summary>Set false to leave out critiq-track.js (data-track-* click events).</summary>
    public bool IncludeEventScript { get; set; } = true;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        output.TagName = null;

        var o = options.Value;
        var siteId = SiteId ?? o.SiteId;
        if (!o.Enabled || siteId <= 0)
        {
            output.SuppressOutput();
            return;
        }

        output.Content.SetHtmlContent(BuildSnippet(o, siteId, TrackerUrl ?? o.TrackerUrl, Nonce, IncludeEventScript));
    }

    internal static string BuildSnippet(CritiqAnalyticsOptions o, int siteId, string trackerUrl, string? nonce, bool includeEventScript)
    {
        var url = trackerUrl.TrimEnd('/') + "/";
        var nonceAttr = string.IsNullOrEmpty(nonce) ? string.Empty : $" nonce=\"{HtmlEncoder.Default.Encode(nonce)}\"";
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"<script{nonceAttr}>\n");
        sb.Append("var _paq = window._paq = window._paq || [];\n");
        if (o.Cookieless)
        {
            sb.Append("_paq.push(['disableCookies']);\n");
        }

        if (o.RespectDoNotTrack)
        {
            sb.Append("_paq.push(['setDoNotTrack', true]);\n");
        }

        if (o.Domains.Count > 0)
        {
            sb.Append(CultureInfo.InvariantCulture, $"_paq.push(['setDomains', {JsonSerializer.Serialize(o.Domains, JsOptions)}]);\n");
        }

        sb.Append("_paq.push(['trackPageView']);\n");
        sb.Append("_paq.push(['enableLinkTracking']);\n");
        if (o.HeartBeat)
        {
            sb.Append("_paq.push(['enableHeartBeatTimer']);\n");
        }

        sb.Append(CultureInfo.InvariantCulture, $"(function(){{var u={JsonSerializer.Serialize(url, JsOptions)};\n");
        sb.Append("_paq.push(['setTrackerUrl', u+'matomo.php']);\n");
        sb.Append(CultureInfo.InvariantCulture, $"_paq.push(['setSiteId', '{siteId}']);\n");
        sb.Append("var d=document, g=d.createElement('script'), s=d.getElementsByTagName('script')[0];\n");
        sb.Append("g.async=true; g.src=u+'matomo.js'; s.parentNode.insertBefore(g,s);})();\n");
        sb.Append("</script>");
        if (includeEventScript)
        {
            sb.Append(CultureInfo.InvariantCulture, $"\n<script src=\"{EventScriptPath}\" defer></script>");
        }

        return sb.ToString();
    }
}
