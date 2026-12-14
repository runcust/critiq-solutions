using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Critiq.Analytics.Tracking;

/// <summary>
/// Renders one <c>&lt;script defer&gt;</c> tag for critiq-analytics.js, configured through data attributes.
/// There's no inline JavaScript, so it works under a strict Content-Security-Policy
/// (allow the Matomo host in script-src, connect-src and img-src).
/// Place <c>&lt;critiq-analytics /&gt;</c> in the layout's <c>&lt;head&gt;</c>.
/// </summary>
[HtmlTargetElement("critiq-analytics", TagStructure = TagStructure.WithoutEndTag)]
public sealed class CritiqAnalyticsTagHelper(IOptions<CritiqAnalyticsOptions> options) : TagHelper
{
    internal const string ScriptPath = "/_content/Critiq.Analytics.Tracking/critiq-analytics.js";

    /// <summary>Overrides <see cref="CritiqAnalyticsOptions.SiteId"/>.</summary>
    public int? SiteId { get; set; }

    /// <summary>Overrides <see cref="CritiqAnalyticsOptions.TrackerUrl"/>.</summary>
    public string? TrackerUrl { get; set; }

    /// <summary>Optional CSP nonce for sites whose policy uses nonces for scripts.</summary>
    public string? Nonce { get; set; }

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

        output.Content.SetHtmlContent(BuildTag(o, siteId, TrackerUrl ?? o.TrackerUrl, Nonce));
    }

    internal static string BuildTag(CritiqAnalyticsOptions o, int siteId, string trackerUrl, string? nonce)
    {
        static string A(string value) => HtmlEncoder.Default.Encode(value);

        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"<script src=\"{ScriptPath}\" defer");
        sb.Append(CultureInfo.InvariantCulture, $" data-tracker-url=\"{A(trackerUrl.TrimEnd('/') + "/")}\"");
        sb.Append(CultureInfo.InvariantCulture, $" data-site-id=\"{siteId}\"");
        if (!o.Cookieless)
        {
            sb.Append(" data-cookies=\"true\"");
        }

        if (!o.RespectDoNotTrack)
        {
            sb.Append(" data-dnt=\"false\"");
        }

        if (!o.HeartBeat)
        {
            sb.Append(" data-heartbeat=\"false\"");
        }

        if (o.Domains.Count > 0)
        {
            sb.Append(CultureInfo.InvariantCulture, $" data-domains=\"{A(string.Join(',', o.Domains))}\"");
        }

        if (!string.IsNullOrEmpty(nonce))
        {
            sb.Append(CultureInfo.InvariantCulture, $" nonce=\"{A(nonce)}\"");
        }

        sb.Append("></script>");
        return sb.ToString();
    }
}
