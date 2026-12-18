# Deploying .NET apps to SmarterASP

Applies to every ASP.NET Core app in this repo (Insights portal now; the API, Identity Provider
and website later). Example: the Insights portal at `insights.critiqsolutions.com`.

## Environments

| GitHub environment | Site | `ASPNETCORE_ENVIRONMENT` | Deploys when |
| --- | --- | --- | --- |
| `dev` | `dev-insights.critiqsolutions.com` | `Staging` | Every merge to `main` (or **Run workflow** → dev) |
| `production` | `insights.critiqsolutions.com` | `Production` | A GitHub release is published (or **Run workflow** → production) |

The dev site reads the real Matomo (with the same view-only token), but `appsettings.Staging.json`
writes every email to `App_Data/mail-pickup` instead of sending it, so no client ever gets a test
report. It has its own SQL Server database, so migrations are tested before production.

## One-time setup in the SmarterASP control panel

Do this once for each site (dev and production):

1. **Domains → Add subdomain** (`insights.critiqsolutions.com`, `dev-insights.critiqsolutions.com`)
   with its own folder, then **SSL → Free SSL** for it.
2. **Website → .NET version**: choose **.NET 10** (ASP.NET Core) for that site.
3. **Databases → MSSQL → Add database**: `insights` and `insightsdev` (letters and numbers only, at most
   18 characters; SmarterASP adds your account prefix, e.g. `db_a99149_insightsdev`). Note the server and login.
4. Give the app-pool user **write** permission on the `App_Data` folder (data-protection keys).
5. **Website → Web Deploy**: turn it on and note the **server**, **site name**, **user name** and
   **password**. (You can also download the `.publishsettings` file, which has the same values.)
6. Optional, for the FTP fallback: **FTP → Add FTP user** limited to the site's folder.

## CI/CD with GitHub Actions

| Workflow | What it does |
| --- | --- |
| [`ci.yml`](../../.github/workflows/ci.yml) | Build, test, vulnerable-package check and Matomo theme lint on every PR and push |
| [`deploy-insights.yml`](../../.github/workflows/deploy-insights.yml) | Builds, tests and publishes the portal once, then deploys it to dev or production |
| [`_deploy-smarterasp.yml`](../../.github/workflows/_deploy-smarterasp.yml) | Shared Web Deploy job; the website, API and Identity apps will reuse it |

A deploy writes the environment's settings into `web.config`, puts the site offline with
`app_offline.htm` while files are copied, never touches `App_Data`, then waits for
`/Account/Login` to answer. The first request after a deploy runs any database migrations.

Uploads use **Web Deploy**. If Web Deploy fails (or isn't set up) and the environment has FTP
secrets, the same deploy falls back to **FTPS**.

### Set up GitHub (once)

In the repo: **Settings → Environments**.

1. Create **`dev`** and **`production`**.
2. On `production`, under **Deployment branches and tags**, allow only `main` and tags (`v*`).
   (GitHub Pro gives private repos environments, their secrets and branch rules, but not
   **Required reviewers**, so production is gated by having to publish a release or press
   **Run workflow**, rather than by an approval click.)
3. In each environment add these **secrets** (values from the Web Deploy page of that site):

   | Secret | Example |
   | --- | --- |
   | `INSIGHTS_WEBDEPLOY_SERVER` | `win8040.site4now.net` |
   | `INSIGHTS_WEBDEPLOY_SITE` | `youraccount-001-site2` |
   | `INSIGHTS_WEBDEPLOY_USERNAME` | `youraccount-001` |
   | `INSIGHTS_WEBDEPLOY_PASSWORD` | |
   | `INSIGHTS_APP_SETTINGS` | the server settings, one `KEY=VALUE` per line (below) |

4. Optional FTP fallback secrets: `INSIGHTS_FTP_SERVER` (e.g. `win8040.site4now.net`),
   `INSIGHTS_FTP_USERNAME`, `INSIGHTS_FTP_PASSWORD`, plus the variable `INSIGHTS_FTP_DIR` if the FTP
   user's home isn't the site folder (e.g. `/insights/`).
5. Add the **variable** `INSIGHTS_URL` (`https://insights.critiqsolutions.com` or
   `https://dev-insights.critiqsolutions.com`), used for the post-deploy check and the link on the run.

`INSIGHTS_APP_SETTINGS` for **production**:

```
ConnectionStrings__Portal=Server=...;Database=db_a99149_insights;User Id=...;Password=...;TrustServerCertificate=True
Matomo__TokenAuth=...
Email__SmtpHost=mail.critiqsolutions.com
Email__UserName=reports@critiqsolutions.com
Email__Password=...
Seed__AdminEmail=you@critiqsolutions.com
Seed__AdminPassword=at-least-12-characters
```

`Seed__AdminPassword` must be at least 12 characters, or the app stops at startup.

For **dev**, use the connection string for `db_a99149_insightsdev`, the same `Matomo__TokenAuth`,
and the two `Seed__` lines. Don't add SMTP settings to dev: without them, emails stay on the server. After the first successful start, sign in and remove the
`Seed__` lines (they're only used when the database has no users).

If the site shows **HTTP Error 500.30** or **502.5** after a deploy, run **Actions → Deploy Insights →
Run workflow** with **stdout logging** ticked, load the site once, then read the newest file in
`App_Data/logs` with the SmarterASP File Manager. Run the workflow again without it once fixed.

To change a setting, edit the secret and re-run the latest deploy (**Actions → Deploy Insights →
Run workflow**). Settings changed by hand in the server's `web.config` are overwritten by the next deploy.

### Releasing to production

1. Merge to `main`; it deploys to dev. Check `dev-insights.critiqsolutions.com`.
2. **Releases → Draft a new release**, tag `v1.2.0` on `main`, **Publish**. That deploys to production.

To roll back, re-run the deploy job of the previous release's workflow run, or publish a release
from the earlier tag.

### Lost admin password

The `Seed__AdminEmail` account is created only once, so changing `Seed__AdminPassword` later does nothing by itself. To get back in:

1. Make sure the environment's `INSIGHTS_APP_SETTINGS` has `Seed__AdminEmail` and the `Seed__AdminPassword` you want (at least 12 characters).
2. Actions → **Deploy Insights** → **Run workflow**, pick the environment and tick **reset-admin-password**.

That run sets the password, clears any lockout and makes sure the account is an admin. The flag lives only in that deploy's `web.config`, so the next deploy removes it.

### Publishing by hand

If GitHub Actions is unavailable:

```bash
dotnet publish src/Analytics/Critiq.Analytics.Portal -c Release -r win-x64 --self-contained false -o publish/insights
```

Upload the contents of `publish/insights` with Web Deploy or FTP, then add the settings above to the
server `web.config` under `<aspNetCore><environmentVariables>`.

## Keeping background jobs running

Shared IIS hosting stops idle app pools. The portal's monthly-draft job catches up the next
time the app wakes, so nothing is lost, but to keep it prompt, point a free uptime monitor at
`https://insights.critiqsolutions.com/Account/Login` every 15 minutes.
