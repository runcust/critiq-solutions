using Critiq.Analytics.Portal.Data;

namespace Critiq.Analytics.Tests.Portal;

public sealed class ClientSiteTests
{
    [Fact]
    public void Empty_recipients_field_binds_to_an_empty_list()
    {
        // An empty textarea is bound as null; saving a site with no recipients used to throw.
        var site = new ClientSite { ReportRecipients = null! };

        Assert.Equal(string.Empty, site.ReportRecipients);
        Assert.Empty(site.RecipientList());
    }

    [Fact]
    public void Recipients_split_on_commas_semicolons_and_new_lines()
    {
        var site = new ClientSite { ReportRecipients = "a@x.test, b@x.test;c@x.test\n d@x.test " };

        Assert.Equal(["a@x.test", "b@x.test", "c@x.test", "d@x.test"], site.RecipientList());
    }
}
