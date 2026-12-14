# Branding

Shared brand assets for every Critiq Solutions app.

| File | Use |
| --- | --- |
| `critiq-logo.svg` | Full logo (mark + wordmark) for headers and documents |
| `critiq-mark.svg` | Square mark for favicons, app icons and small spaces |
| `tokens.css` | CSS custom properties: colors, font, radius |
| `tokens.json` | The same tokens for non-CSS consumers (mobile apps, build scripts) |

> The logo and palette are **placeholders** until the official Critiq Solutions brand is final.
> When it is, replace these files and update the copies below.

## Where the brand is applied

| App | Location |
| --- | --- |
| Insights portal | `src/Analytics/Critiq.Analytics.Portal/wwwroot/css/insights.css` and `wwwroot/img/` |
| Report emails | Color constants in `src/Analytics/Critiq.Analytics.Portal/Services/ReportEmailRenderer.cs` |
| Matomo admin UI | `deploy/matomo/plugins/CritiqTheme/CritiqTheme.php` and `stylesheets/theme.less` |
