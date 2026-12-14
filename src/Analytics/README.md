# Analytics (CRITIQ Insights)

Branded web analytics for Critiq Solutions clients, built on a self-hosted Matomo server.

| Project | What it does |
| --- | --- |
| `Critiq.Analytics.Matomo` | Typed client for the Matomo Reporting API, plus `AnalyticsSnapshotService` that gathers a full dashboard for a site and period |
| `Critiq.Analytics.Portal` | **CRITIQ Insights**: internal dashboard and the client report review workflow (ASP.NET Core Razor Pages) |
| `Critiq.Analytics.Tracking` | `<critiq-analytics />` tag helper and `critiq-analytics.js` (one CSP-safe script: Matomo loader + `data-track-*` click events) for client websites |

Matomo's own setup lives in [`deploy/matomo`](../../deploy/matomo), and per-client
configuration in [`clients/`](../../clients). The end-to-end flow is described in
[`docs/analytics/overview.md`](../../docs/analytics/overview.md).
