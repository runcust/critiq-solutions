using Critiq.Analytics.Portal.Data;
using Critiq.Analytics.Portal.Services;

namespace Critiq.Analytics.Tests.Portal;

public class ReportEmailRendererTests
{
    [Fact]
    public void Paragraphs_and_bullets_are_rendered_and_encoded()
    {
        var html = ReportEmailRenderer.RenderParagraphs("First <b>line</b>\nsame paragraph\n\n- one\n- two & three");

        Assert.Contains("First &lt;b&gt;line&lt;/b&gt;<br>same paragraph", html);
        Assert.Contains("<li style=\"margin-bottom:4px;\">two &amp; three</li>", html);
    }

    [Fact]
    public void Email_without_snapshot_still_renders_narrative()
    {
        var report = new ClientReport
        {
            Title = "Report",
            Summary = "All good",
            PeriodStart = new DateOnly(2026, 11, 1),
            PeriodEnd = new DateOnly(2026, 11, 30),
            InternalNotes = "do not leak",
        };

        var html = ReportEmailRenderer.RenderHtml(report, null);

        Assert.Contains("All good", html);
        Assert.Contains("Nov 1 – Nov 30, 2026", html);
        Assert.DoesNotContain("do not leak", html);
    }
}
