# Architecture

`critiq-solutions` is a monorepo for every Critiq Solutions application. Each product area
has its own folder under `src/`, shared code lives in `src/Shared`, and everything builds
from one solution (`CritiqSolutions.slnx`) with shared settings and central package versions.

## Repository layout

```
critiq-solutions/
├─ CritiqSolutions.slnx         one solution for all .NET projects
├─ Directory.Build.props        shared build settings (.NET 10, nullable, warnings as errors)
├─ Directory.Packages.props     central NuGet versions
├─ global.json                  pinned .NET SDK
├─ branding/                    logo, colors and type tokens used by every app
├─ clients/                     per-client configuration (Matomo sites, goals, reports)
├─ deploy/                      hosting setup: SmarterASP, Matomo
├─ docs/                        architecture, decisions (adr/), product guides
├─ src/
│  ├─ Analytics/                CRITIQ Insights: Matomo client, portal, tracking tag   ← built
│  ├─ Api/                      Web API for critiqsolutions.com and mobile apps        (planned)
│  ├─ Commerce/                 nopCommerce store, plugins and theme                   (planned)
│  ├─ Identity/                 Critiq Identity Provider (OpenID Connect)              (planned)
│  ├─ Mobile/                   iOS and Android apps                                   (planned)
│  ├─ Web/                      critiqsolutions.com website                            (planned)
│  └─ Shared/                   code used by more than one app
└─ tests/                       mirrors src/ (tests/Analytics, tests/Api, ...)
```

## Conventions

- **Project names**: `Critiq.<Area>.<Part>`, e.g. `Critiq.Analytics.Portal`, `Critiq.Api.Infrastructure`.
- **Folders**: `src/<Area>/<Project>/`, tests in `tests/<Area>/<Project>.Tests/`.
- **Dependencies** flow one way: apps → their area's libraries → `src/Shared`. Areas don't
  reference each other's projects; they talk over HTTP/OIDC.
- **Package versions** go in `Directory.Packages.props` only.
- **Secrets** never go in git: user secrets locally, environment variables on the server.
- **Branding** comes from `/branding`; copies in apps are noted in `branding/README.md`.

## Hosting map (SmarterASP.NET)

| Host name | App | Stack |
| --- | --- | --- |
| `analytics.critiqsolutions.com` | Matomo | PHP 8 + MySQL 8 |
| `insights.critiqsolutions.com` | CRITIQ Insights portal | ASP.NET Core 10 + SQL Server |
| `dev-insights.critiqsolutions.com` | Insights portal, dev (real Matomo, emails not sent) | ASP.NET Core 10 + SQL Server |
| `critiqsolutions.com` | Website (planned) | ASP.NET Core |
| `api.critiqsolutions.com` | Web API (planned) | ASP.NET Core |
| `id.critiqsolutions.com` | Identity Provider (planned) | ASP.NET Core |
| `shop.critiqsolutions.com` | nopCommerce (planned) | ASP.NET Core + SQL Server |

```mermaid
flowchart LR
  subgraph Clients' websites
    C1[baltimorecarnival.org]
  end
  C1 -- cookieless tracking --> M[(Matomo<br/>analytics.critiqsolutions.com)]
  M -- scheduled reports --> T[Critiq team inbox]
  M -- Reporting API --> P[CRITIQ Insights portal]
  P -- reviewed report email --> CT[Client team]
  ID[Identity Provider] -. future sign-in .-> P
  ID -.-> API[Web API] & SHOP[nopCommerce] & MOB[Mobile apps]
```

Deployments run from GitHub Actions: every merge to `main` goes to the dev site, and a published
GitHub release or a manual run goes to production. See [`deploy/smarterasp`](../deploy/smarterasp/README.md#cicd-with-github-actions).

## Decisions

See [`docs/adr`](adr/) for the reasoning behind the main choices.
