# Baltimore Caribbean Carnival (baltimorecarnival.org)

| | |
| --- | --- |
| Matomo definition | [`analytics.json`](analytics.json) |
| Matomo site ID | _fill in after running the provisioning script_ |
| Tracking | Cookieless, no consent banner needed |
| Internal reports | Weekly (HTML) and monthly (PDF) from Matomo to analytics@critiqsolutions.com |
| Client reports | Monthly draft in Critiq Insights, reviewed and approved by Critiq, then emailed to the carnival team |

## 1. Add tracking to the site

The carnival site is a custom ASP.NET Core application, so use the tag helper (A).
Option B is kept for future clients on .NET Framework or non-.NET sites.

### A. ASP.NET Core: tag helper (use this for the carnival site)

1. Reference the `Critiq.Analytics.Tracking` project (or the package once it's published to a feed):
   ```xml
   <ProjectReference Include="path/to/critiq-solutions/src/Analytics/Critiq.Analytics.Tracking/Critiq.Analytics.Tracking.csproj" />
   ```
2. `Program.cs`:
   ```csharp
   builder.Services.AddCritiqAnalyticsTracking(builder.Configuration);
   ```
3. `appsettings.json` (and `"Enabled": false` in `appsettings.Development.json`):
   ```json
   "CritiqAnalytics": {
     "TrackerUrl": "https://analytics.critiqsolutions.com/",
     "SiteId": 1
   }
   ```
4. `_ViewImports.cshtml`: `@addTagHelper *, Critiq.Analytics.Tracking`
5. `_Layout.cshtml`, just before `</head>`: `<critiq-analytics />`
   (with a Content-Security-Policy nonce: `<critiq-analytics nonce="@nonce" />`).

### B. Other sites (.NET Framework, static HTML, CMS): plain snippet

Paste this before `</head>` in `_Layout.cshtml` or the master page, with the real site ID,
and copy [`critiq-track.js`](../../src/Analytics/Critiq.Analytics.Tracking/wwwroot/critiq-track.js) to `/Scripts/`:

```html
<script>
  var _paq = window._paq = window._paq || [];
  _paq.push(['disableCookies']);
  _paq.push(['setDoNotTrack', true]);
  _paq.push(['trackPageView']);
  _paq.push(['enableLinkTracking']);
  _paq.push(['enableHeartBeatTimer']);
  (function() {
    var u = "https://analytics.critiqsolutions.com/";
    _paq.push(['setTrackerUrl', u + 'matomo.php']);
    _paq.push(['setSiteId', '1']);
    var d = document, g = d.createElement('script'), s = d.getElementsByTagName('script')[0];
    g.async = true; g.src = u + 'matomo.js'; s.parentNode.insertBefore(g, s);
  })();
</script>
<script src="/Scripts/critiq-track.js" defer></script>
```

If the site sends a Content-Security-Policy header, allow `https://analytics.critiqsolutions.com`
in `script-src` and `connect-src`.

## 2. Tag the important clicks

Add `data-track-*` attributes to links and buttons. Clicks become Matomo events, and the
goals in `analytics.json` turn them into conversions:

| What | Category (goal) | Action | Name (free text, where on the page) |
| --- | --- | --- | --- |
| Buy tickets links | `Tickets` | `Click` | `Header`, `Home hero`, `Lineup page`… |
| Donate buttons | `Donations` | `Click` | `Footer`, `Donate page - $25`… |
| Vendor application | `Vendors` | `Click` | `Vendors page` |
| Newsletter signup | `Newsletter` | `Submit` | `Footer form` |

```html
<a href="https://tickets.example.com/carnival"
   data-track-category="Tickets" data-track-action="Click" data-track-name="Home hero">Buy tickets</a>

<a href="/donate" class="btn"
   data-track-category="Donations" data-track-action="Click" data-track-name="Header">Donate</a>
```

From JavaScript (for example after a newsletter form posts successfully):

```js
window.critiqTrack('Newsletter', 'Submit', 'Footer form');
```

Keep category names exactly as above: the goals match them exactly. Outbound links
(such as the ticketing site) and file downloads are also tracked automatically.

## 3. Check it works

1. Open the site in a normal browser window (ad blockers and Do Not Track will hide you).
2. In Matomo, open **Visitors → Real-time**: your visit should appear within seconds.
3. Click a ticket link and check **Behaviour → Events**.
4. In your browser's dev tools, **Application → Cookies** should show no `_pk_` cookies.
