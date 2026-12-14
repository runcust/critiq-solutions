using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Critiq.Analytics.Tests.Portal;

public sealed class PortalWebTests(PortalWebTests.Factory factory) : IClassFixture<PortalWebTests.Factory>
{
    public sealed class Factory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Database:Provider", "Sqlite");
            builder.UseSetting("ConnectionStrings:Portal", "Data Source=:memory:");
            builder.UseSetting("Matomo:TokenAuth", "test");
            builder.UseSetting("Portal:MonthlyDrafts:Enabled", "false");
            builder.UseSetting("DataProtection:KeysPath", Path.Combine(Path.GetTempPath(), "critiq-insights-test-keys"));
        }
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Reports")]
    [InlineData("/Sites")]
    [InlineData("/Admin/Users")]
    public async Task Pages_require_sign_in(string path)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login", response.Headers.Location?.PathAndQuery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_page_is_public_and_branded()
    {
        var client = factory.CreateClient();
        var html = await client.GetStringAsync(new Uri("/Account/Login", UriKind.Relative));
        Assert.Contains("Sign in to Insights", html, StringComparison.Ordinal);
        Assert.Contains("critiq-logo", html, StringComparison.Ordinal);
        Assert.Contains("alt=\"Critiq Solutions\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Static_css_is_served_without_sign_in()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync(new Uri("/css/insights.css", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
