# Matomo on SmarterASP

How to install the Critiq analytics server at **analytics.critiqsolutions.com** on
SmarterASP.NET Windows/IIS hosting. Matomo itself is not stored in this repo; only
our customizations are:

| Path | What it is |
| --- | --- |
| `plugins/CritiqTheme/` | Critiq brand theme for the Matomo UI |
| `config/config.ini.additions.php` | Settings to merge into Matomo's `config/config.ini.php` |
| `provisioning/Provision-MatomoSite.ps1` | Creates a client site, its goals and internal email reports from `clients/<client>/analytics.json` |

## Requirements

Matomo 6 needs **PHP 8.1+** and **MySQL 8.0+** (or MariaDB 10.6+). In the SmarterASP
control panel you need:

- PHP 8.2 or newer enabled for the site, with `pdo_mysql`, `mysqli`, `gd`, `mbstring`,
  `curl`, `xml`, `zip` and `openssl` (Matomo's System Check lists anything missing).
- A MySQL 8 database. Note its host, name, user and password.
- A mailbox such as `reports@critiqsolutions.com` for outgoing reports.

## 1. Create the subdomain and SSL

1. **Domains → Add subdomain**: `analytics.critiqsolutions.com`, pointing at a new folder, e.g. `\analytics`.
2. Point DNS for `analytics` at SmarterASP (automatic if their DNS hosts the domain).
3. **SSL → Free SSL (Let's Encrypt)** for `analytics.critiqsolutions.com`.
4. Set the site's PHP version to 8.2+ in **Website → PHP Version**.

## 2. Upload and install Matomo

1. Download the latest Matomo 6 release from <https://matomo.org/download/> and unzip it.
2. Upload the *contents* of the `matomo` folder (not the folder itself) to the subdomain folder (File Manager, FTP, or Web Deploy).
3. Upload `plugins/CritiqTheme` from this repo into Matomo's `plugins/` folder.
4. Delete SmarterASP's placeholder `index.html` from the site folder, or it is served instead of Matomo.
5. `tmp/` and `config/` must be writable by the site. On SmarterASP they normally already are; the
   installer's **System Check** flags them if not. If it does, use **Fix ACL** in the site's
   **VSDeploy** panel (Websites → the site → VSDeploy), or ask SmarterASP support.
6. Browse to `https://analytics.critiqsolutions.com/` and follow the installer:
   - Database server/user/password/name from the MySQL database you created, table prefix `matomo_`.
   - Create the **super user** with a strong password and a Critiq address.
   - Skip adding a website in the installer; the provisioning script does it.
7. Matomo writes its own `web.config` files for IIS during install (they hide `config/`,
   `tmp/`, `core/` and `lang/`). Don't replace them, and check after each upgrade that
   `https://analytics.critiqsolutions.com/config/config.ini.php` returns 404.

## 3. Apply Critiq settings

1. Copy the sections of `config/config.ini.additions.php` into Matomo's `config/config.ini.php`
   and fill in the SMTP password.
2. **Administration → Plugins → Manage Themes**: activate **CritiqTheme**.
3. **Administration → System → General settings**:
   - *Branding*: use a custom logo and upload `plugins/CritiqTheme/images/critiq-logo.svg` and `critiq-mark.svg`.
   - *Archiving*: keep "Archive reports when viewed from the browser" on, with
     "Archive reports at most every X seconds" at 900 (15 minutes).
   - *Email server*: send a test email.
4. **Administration → Privacy → Anonymize data**: set "Regularly delete old raw data"
   to 400 days (raw visitor logs; aggregated reports are kept). This step asks for your password,
   which is why the provisioning script can't do it.

## 4. Add client sites

**From GitHub (no PowerShell needed):** add the repository secret `MATOMO_SUPERUSER_TOKEN`
(a super user token from Administration → Personal → Security → Auth tokens), then run
**Actions → Provision Matomo site → Run workflow** with the client's folder name. Tick
*configure-privacy* the first time on a new Matomo. The site ID is shown on the run's summary page.

**Or from your computer:**

```powershell
# PowerShell 7+. The token is in Administration > Personal > Security > Auth tokens.
$env:MATOMO_TOKEN = '<super user token>'
./deploy/matomo/provisioning/Provision-MatomoSite.ps1 `
    -MatomoUrl https://analytics.critiqsolutions.com/ `
    -SiteFile ./clients/baltimore-carnival/analytics.json `
    -ConfigurePrivacy   # first run only: IP anonymization + forced cookieless tracking
```

It prints the Matomo **site ID**. Use it in the client site's tracking config
(see `clients/baltimore-carnival/README.md`) and when adding the site in the Insights portal.
Run with `-WhatIf` to preview. Re-running is safe; existing items are skipped.

## 5. Create the portal's API user

The Insights portal reads reports through the API. Don't give it the super user token:

1. **Administration → System → Users → Invite a new user**: `insights-api@critiqsolutions.com`.
2. Give it **View** access to every client site.
3. Sign in as that user, create an auth token, and put it in the portal's
   `Matomo__TokenAuth` setting (see `src/Analytics/Critiq.Analytics.Portal/README.md`).

## Privacy defaults (why there's no cookie banner)

- Tracking is **cookieless**, enforced in two places: Matomo's "force cookieless tracking"
  setting (applied by `-ConfigurePrivacy`) and `disableCookies` in the tracking tag.
- IP addresses are anonymized to 2 bytes (e.g. 192.168.x.x) before storage.
- Visitors who send Do Not Track or Global Privacy Control are not tracked.
- Data stays on Critiq's own server; nothing is shared with third parties.

This setup is commonly used without a consent banner under GDPR/ePrivacy guidance for
audience measurement, and it fits US state privacy laws. Mention Matomo analytics in
each client's privacy policy. This is not legal advice; confirm for clients with special requirements.

## Archiving as traffic grows

Browser-triggered archiving is fine for low-traffic sites. If dashboards get slow, switch to
an hourly web cron: turn off browser archiving, then have a scheduler POST the super user token to
`https://analytics.critiqsolutions.com/misc/cron/archive.php` (`token_auth=<token>`) every hour,
using an uptime monitor or SmarterASP's scheduled task feature if your plan has one.
See <https://matomo.org/docs/setup-auto-archiving/>.

## Upgrades

Use **Administration → System → Updates** (one-click update), or upload the new release over the
old files, keeping `config/config.ini.php` and `plugins/CritiqTheme`. Back up the MySQL
database first. Bump `plugin.json` in CritiqTheme if a new major Matomo version needs it.
