# Identity (planned)

The Critiq Identity Provider: one sign-in (OpenID Connect / OAuth 2.0) for every Critiq app.

Planned projects:

```
src/Identity/
  Critiq.Identity.Server/   # ASP.NET Core + ASP.NET Core Identity + an OIDC server library
  Critiq.Identity.Admin/    # optional admin UI for users, clients and roles
```

Clients it will serve: the Insights portal (staff first, then client logins), the Web API,
the mobile apps (authorization code + PKCE), nopCommerce, and critiqsolutions.com.
The OIDC server library (OpenIddict, free, or Duende IdentityServer, commercial license) is still to be chosen.

When it's live, the Insights portal swaps its local ASP.NET Core Identity accounts for OIDC sign-in,
and client users can be given access to only their own sites.
