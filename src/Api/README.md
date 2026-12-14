# API (planned)

The backend for critiqsolutions.com and the mobile apps: an ASP.NET Core Web API,
secured with tokens from the Critiq Identity Provider.

```
src/Api/
  Critiq.Api/                # HTTP endpoints, auth, OpenAPI
  Critiq.Api.Application/    # use cases
  Critiq.Api.Infrastructure/ # EF Core, external services
```

Shared code (email, options, common types) goes in `src/Shared`, not here.
