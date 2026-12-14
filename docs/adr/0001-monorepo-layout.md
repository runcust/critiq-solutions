# 1. One repository for all Critiq Solutions apps

Date: 2026-12-14 · Status: accepted

## Context

Critiq Solutions will run several apps: analytics (CRITIQ Insights), an e-commerce store on
nopCommerce, an Identity Provider, a Web API for critiqsolutions.com and mobile apps, and the
website itself. Most are .NET, are built by a small team, and share branding, email and auth.

## Decision

Keep them in one repository, grouped by product area under `src/<Area>/`, with one solution,
shared `Directory.Build.props`, central package management and a pinned SDK. Areas don't
reference each other's projects; shared code goes in `src/Shared` only once two apps need it.
Third-party code (nopCommerce, Matomo) is kept apart from ours: Matomo isn't stored at all (only
our theme, config and scripts are), and nopCommerce will be a pinned subtree with our plugins beside it.

## Consequences

- One place to build, test and review; a change that spans apps is one pull request.
- CI must build only what changed as the repo grows (path filters per area).
- Each app still deploys on its own (separate sites on SmarterASP).
