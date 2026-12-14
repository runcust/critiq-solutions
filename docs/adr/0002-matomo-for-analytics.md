# 2. Matomo as the analytics engine, with our own portal on top

Date: 2026-12-14 · Status: accepted

## Context

Critiq needs Google-Analytics-style tracking for client websites (starting with
baltimorecarnival.org), branded for resale, with reports that Critiq reviews before clients see them.
Hosting is SmarterASP.NET (Windows/IIS), which offers PHP, MySQL, SQL Server and ASP.NET Core,
but not Node, Docker or PostgreSQL.

## Decision

- Self-host **Matomo** (PHP + MySQL) for collection, storage and reporting. Plausible, Umami and
  PostHog were ruled out because they need Node, Docker or PostgreSQL.
- Brand Matomo's own UI with a theme plugin (free) instead of the paid White Label plugin.
- Build **CRITIQ Insights** (ASP.NET Core) on the Matomo Reporting API for the branded dashboard
  and the draft → review → approve → send workflow. Matomo's scheduled reports go only to Critiq's inbox.
- Track **cookieless** with anonymized IPs, so no consent banner is needed in most cases.
- Insights is internal-only to start; client logins will come through the Critiq Identity Provider.

## Consequences

- Clients never see unreviewed data, and every report is in Critiq's brand.
- Cookieless tracking counts returning visitors less accurately than cookies.
- Matomo upgrades are manual (one-click updater) and need a database backup first.
