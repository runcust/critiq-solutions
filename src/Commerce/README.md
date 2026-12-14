# Commerce (planned)

E-commerce for Critiq Solutions, built on [nopCommerce](https://www.nopcommerce.com/) (ASP.NET Core, SQL Server).

Planned layout, so our code stays separate from nopCommerce's and upgrades stay simple:

```
src/Commerce/
  nopCommerce/                      # upstream source pinned to a release tag (git subtree), never edited
  Plugins/Critiq.Plugin.<Feature>/  # our nopCommerce plugins (payments, integrations, widgets)
  Themes/Critiq/                    # storefront theme using /branding tokens
  README.md                         # version, how to build, how to upgrade nopCommerce
```

Integration points with the rest of the repo:

- Sign-in through the Critiq Identity Provider (`src/Identity`) via an external-auth plugin.
- Storefront analytics through Matomo's e-commerce tracking and `Critiq.Analytics.Tracking`.
- Deployment as described in `deploy/smarterasp`.
