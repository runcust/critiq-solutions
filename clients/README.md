# Clients

One folder per Critiq Solutions client, holding the configuration Critiq manages for them.
Client website code does not live here (it stays in each client's own repository).

| Folder | Client |
| --- | --- |
| `baltimore-carnival/` | Baltimore Caribbean Carnival (baltimorecarnival.org) |

## Adding a client

1. Copy `baltimore-carnival/analytics.json` to `clients/<client>/analytics.json` and edit the
   site name, URLs, goals and internal report recipients.
2. Run `deploy/matomo/provisioning/Provision-MatomoSite.ps1` with it to create the Matomo site.
3. Add tracking to the client's website (see `baltimore-carnival/README.md`).
4. In the Insights portal, **Client sites → Add a site** with the Matomo site ID and the
   client contacts who should receive reviewed reports.
