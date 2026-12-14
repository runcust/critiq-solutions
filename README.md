# Critiq Solutions

Source for every [critiqsolutions.com](https://critiqsolutions.com) application, in one repository.

| Area | Folder | Status |
| --- | --- | --- |
| **CRITIQ Insights**: branded web analytics on Matomo, with a reviewed client-report workflow | [`src/Analytics`](src/Analytics) | Built |
| E-commerce on nopCommerce | [`src/Commerce`](src/Commerce) | Planned |
| Identity Provider (single sign-on) | [`src/Identity`](src/Identity) | Planned |
| Web API for the website and mobile apps | [`src/Api`](src/Api) | Planned |
| critiqsolutions.com website | [`src/Web`](src/Web) | Planned |
| Mobile apps | [`src/Mobile`](src/Mobile) | Planned |

Also: [`branding/`](branding) (logo and colors), [`clients/`](clients) (per-client setup),
[`deploy/`](deploy) (SmarterASP and Matomo hosting) and [`docs/`](docs) (architecture and decisions).
Start with [`docs/architecture.md`](docs/architecture.md).

## Build and test

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet build CritiqSolutions.slnx
dotnet test CritiqSolutions.slnx
```

To try the analytics portal on your own computer, see [`docs/local-testing.md`](docs/local-testing.md).

## Getting analytics running for a client

1. [Install Matomo on SmarterASP](deploy/matomo/README.md)
2. [Set up the client in Matomo and add tracking to their site](clients/baltimore-carnival/README.md)
3. [Deploy the Insights portal](deploy/smarterasp/README.md) ([portal docs](src/Analytics/Critiq.Analytics.Portal/README.md))
4. [How the review-then-send workflow works](docs/analytics/overview.md)
