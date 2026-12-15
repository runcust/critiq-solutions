# Baltimore Caribbean Carnival (baltimorecarnival.org)

| | |
| --- | --- |
| Site code | `runcust/baltimore-washington-one-carnival` (ASP.NET Core 10, Razor Pages), locally `~/Projects/baltimorecarnival.org-2.0/site-src` |
| Matomo definition | [`analytics.json`](analytics.json) |
| Matomo site ID | Local: `1`. Servers (analytics.critiqsolutions.com): `2`. Matomo accepts only baltimorecarnival.org hits, so the dev server isn't counted |
| Tracking | Cookieless, no consent banner needed, respects Do Not Track |
| Internal reports | Weekly (HTML) and monthly (PDF) from Matomo to analytics@critiqsolutions.com |
| Client reports | Monthly draft in Critiq Insights, reviewed and approved by Critiq, then emailed to the carnival team |

## What gets tracked

| What | Event category / action / name | Goal |
| --- | --- | --- |
| Every page view, time on page, outbound links, PDF downloads | automatic | |
| Tickets buttons (header, home, events, tickets page) | `Tickets` / `Click` or `Buy` / where | **Ticket link click** |
| Links to the vendors page, vendor packet PDF | `Vendors` / `Click` or `Download packet` / where | **Vendor interest click** |
| Links to the sponsors page | `Sponsors` / `Click` / where | |
| A form posted successfully | `Forms` / `<form> submitted` / page | **Vendor application submitted**, **Sponsor inquiry submitted**, **Band registration submitted** |

> The two "Buy Tickets" buttons on /tickets still say "On Sale Soon" (no ticket link yet). Clicks on them
> still count, which shows demand before sales open. Once real ticket URLs are in, the same tags keep working.

## Add tracking to the carnival app (6 changes)

All paths are under `site-src/src/BaltimoreCarnival.Web/`.

### 1. Add the script file

Copy [`critiq-analytics.js`](../../src/Analytics/Critiq.Analytics.Tracking/wwwroot/critiq-analytics.js)
to `wwwroot/js/critiq-analytics.js`. It loads Matomo and handles `data-track-*` clicks, with no inline
JavaScript, so it works with the site's strict Content-Security-Policy.

### 2. Configuration

`appsettings.json`: add (used by the dev and production servers; `SiteId: 0` in a server's
`appsettings.Production.json` turns tracking off there):

```json
"CritiqAnalytics": {
  "TrackerUrl": "https://analytics.critiqsolutions.com/",
  "SiteId": 2
}
```

`appsettings.Development.json`: add (your local Matomo):

```json
"CritiqAnalytics": {
  "TrackerUrl": "http://localhost:8080/",
  "SiteId": 1
}
```

### 3. Allow Matomo in the Content-Security-Policy (`SecurityHeaders.cs`)

The browser blocks scripts and requests to hosts not in the policy. Add the Matomo origin to `script-src`,
`img-src` and `connect-src`, read from configuration so local and production differ:

```csharp
// Replace the ContentSecurityPolicy method signature and these three lines:
public static string ContentSecurityPolicy(bool upgradeInsecureRequests, string analyticsOrigin = "") => string.Join("; ", new[]
{
    "default-src 'self'",
    $"script-src 'self' {string.Join(' ', ScriptSources)} {analyticsOrigin}".TrimEnd(),
    // ... style-src and font-src unchanged ...
    $"img-src 'self' data: blob: https: {analyticsOrigin}".TrimEnd(),
    $"connect-src 'self' https://www.instagram.com {analyticsOrigin}".TrimEnd(),
    // ... the rest unchanged ...
}.Concat(upgradeInsecureRequests ? ["upgrade-insecure-requests"] : []));

public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, bool httpsEnforced)
{
    // Critiq analytics (Matomo): allowed only when it's switched on in configuration.
    var appConfig = app.ApplicationServices.GetRequiredService<IConfiguration>();
    var analyticsOrigin = appConfig.GetValue("CritiqAnalytics:SiteId", 0) > 0
        && Uri.TryCreate(appConfig["CritiqAnalytics:TrackerUrl"], UriKind.Absolute, out var trackerUri)
            ? trackerUri.GetLeftPart(UriPartial.Authority)
            : "";
    var enforcedPolicy = ContentSecurityPolicy(upgradeInsecureRequests: httpsEnforced, analyticsOrigin);
    var reportOnlyPolicy = ContentSecurityPolicy(upgradeInsecureRequests: false, analyticsOrigin);
    // ... the rest unchanged ...
```

### 4. Load the script (`Pages/Shared/_Layout.cshtml`)

At the top, with the other `@inject` lines:

```cshtml
@inject IConfiguration Configuration
```

At the bottom, right after `<script src="/js/carnival.js" defer asp-append-version="true"></script>`:

```cshtml
@{ var analyticsSiteId = Configuration.GetValue("CritiqAnalytics:SiteId", 0); }
@if (analyticsSiteId > 0)
{
    <script src="/js/critiq-analytics.js" defer asp-append-version="true"
            data-tracker-url="@Configuration["CritiqAnalytics:TrackerUrl"]" data-site-id="@analyticsSiteId"></script>
}
```

### 5. Tag the important links

Add the `data-track-*` attributes shown to these existing links (keep everything else as is):

| File, line | Link | Add |
| --- | --- | --- |
| `Pages/Shared/_Layout.cshtml` 116 | header Tickets | `data-track-category="Tickets" data-track-name="Header"` |
| `Pages/Shared/_Layout.cshtml` 177 | footer Become a Vendor | `data-track-category="Vendors" data-track-name="Footer"` |
| `Pages/Shared/_Layout.cshtml` 178 | footer Become a Sponsor | `data-track-category="Sponsors" data-track-name="Footer"` |
| `Pages/Index.cshtml` 30 | hero Tickets | `data-track-category="Tickets" data-track-name="Home hero"` |
| `Pages/Index.cshtml` 46 | slider Become a Vendor | `data-track-category="Vendors" data-track-name="Home slider"` |
| `Pages/Index.cshtml` 47 | slider Become a Sponsor | `data-track-category="Sponsors" data-track-name="Home slider"` |
| `Pages/Index.cshtml` 228 | flyer Apply Online | `data-track-category="Vendors" data-track-name="Home flyer"` |
| `Pages/Events.cshtml` 35 | J'ouvert Tickets | `data-track-category="Tickets" data-track-name="Events - J'ouvert"` |
| `Pages/Tickets.cshtml` 33 | Buy Tickets (J'ouvert) | `data-track-category="Tickets" data-track-action="Buy" data-track-name="J'ouvert"` |
| `Pages/Tickets.cshtml` 63 | Buy Tickets (festival) | `data-track-category="Tickets" data-track-action="Buy" data-track-name="Festival"` |
| `Pages/About.cshtml` 78 | Vendors link | `data-track-category="Vendors" data-track-name="About FAQ"` |
| `Pages/Vendors.cshtml` 178 | vendor packet PDF | `data-track-category="Vendors" data-track-action="Download packet" data-track-name="Vendors page"` |

Example (`_Layout.cshtml` line 116):

```html
<a href="/tickets" class="btn-main" aria-label="Tickets" data-track-category="Tickets" data-track-name="Header"><i class="fa fa-ticket" aria-hidden="true"></i><span>Tickets</span></a>
```

### 6. Count successful form submissions (`wwwroot/js/carnival.js`)

Inside the form handler, in the `if (res.ok) {` branch (around line 80), add as the first line:

```js
if (window.critiqTrack) {
    var formNames = { vendor: 'Vendor application', sponsor: 'Sponsor inquiry', band: 'Band registration', magazine: 'Magazine ad order', contact: 'Contact message' };
    var formKey = $form.find('input[name="_form"]').val();
    window.critiqTrack('Forms', (formNames[formKey] || formKey) + ' submitted', location.pathname);
}
```

Then run the site's tests (`dotnet test` in `site-src`), since a test may check the exact security headers.

## Run it locally against the local Matomo

1. Start Matomo (from the critiq-solutions repo): `docker compose -f deploy/local/docker-compose.yml up -d`, then open
   <http://localhost:8080> and finish the installer. For the first website enter **Baltimore Caribbean Carnival**,
   URL **https://baltimorecarnival.org**, time zone **America/New_York**, ecommerce off.
2. Create a token: **Administration → Personal → Security → Create new token** (super user).
3. Add the local URL, goals and internal reports (from the critiq-solutions repo, PowerShell 7):
   ```bash
   pwsh deploy/matomo/provisioning/Provision-MatomoSite.ps1 -MatomoUrl http://localhost:8080/ -Token <token> \
     -SiteFile clients/baltimore-carnival/analytics.json -AdditionalUrls http://localhost:5000 -ConfigurePrivacy
   ```
4. Run the carnival site in Development (forms write emails to `App_Data/outbox` instead of sending them):
   ```bash
   cd ~/Projects/baltimorecarnival.org-2.0/site-src
   ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/BaltimoreCarnival.Web -- \
     --Https:Enforce=false \
     --FeatureManagement:vendor-application=true \
     --FeatureManagement:sponsorship-commitment=true \
     --FeatureManagement:band-registration=true
   ```
5. Open <http://localhost:5000> in a normal browser window (ad blockers off, Do Not Track off), click around,
   and watch **Visitors → Real-time** in Matomo. Clicks show under **Behaviour → Events** and **Goals**.
   In dev tools, **Application → Cookies** should show no `_pk_` cookies.
6. To see it in Critiq Insights, restart the portal on real data:
   ```bash
   pkill -f Critiq.Analytics.Portal
   cd ~/Projects/critiq-solutions/src/Analytics/Critiq.Analytics.Portal
   dotnet run --launch-profile http -- --Matomo:UseSampleData=false --Matomo:BaseUrl=http://localhost:8080/ --Matomo:TokenAuth=<token>
   ```
   Under **Client sites**, edit the sample site (Matomo ID 1) and rename it. On the dashboard, choose **Custom**
   with today as the end date to see today's clicks.

## Going live later

When Matomo is running at analytics.critiqsolutions.com: provision the site there (without `-AdditionalUrls`),
put the production site ID in `appsettings.json` (`CritiqAnalytics:SiteId`), deploy the carnival site, and add a
line about Matomo analytics to the site's privacy policy.
