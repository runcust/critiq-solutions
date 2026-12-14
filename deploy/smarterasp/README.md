# Deploying .NET apps to SmarterASP

Applies to every ASP.NET Core app in this repo (Insights portal now; the API, Identity Provider
and website later). Example: the Insights portal at `insights.critiqsolutions.com`.

## One-time setup in the SmarterASP control panel

1. **Domains → Add subdomain** `insights.critiqsolutions.com` with its own folder (e.g. `\insights`),
   then **SSL → Free SSL** for it.
2. **Website → .NET version**: choose **.NET 10** (ASP.NET Core) for that site.
3. **Databases → MSSQL → Add database** (e.g. `critiq_insights`). Note the connection string.
4. Give the app-pool user **write** permission on the `App_Data` folder (data-protection keys).
5. Enable **Web Deploy** for the site and note the publish settings, or use FTP.

## Publish

```bash
dotnet publish src/Analytics/Critiq.Analytics.Portal -c Release -r win-x64 --self-contained false -o publish/insights
```

Upload the contents of `publish/insights` to the site folder (Web Deploy from Visual Studio
works too: right-click the project → Publish → Import Profile → the `.publishsettings` file
from SmarterASP).

## Secrets

Don't put secrets in `appsettings.json`. On IIS, set them as environment variables in the
published `web.config` on the server (this file isn't in git):

```xml
<aspNetCore processPath="dotnet" arguments=".\Critiq.Analytics.Portal.dll" hostingModel="inprocess">
  <environmentVariables>
    <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
    <environmentVariable name="ConnectionStrings__Portal" value="Server=...;Database=critiq_insights;User Id=...;Password=...;TrustServerCertificate=True" />
    <environmentVariable name="Matomo__TokenAuth" value="..." />
    <environmentVariable name="Email__SmtpHost" value="mail.critiqsolutions.com" />
    <environmentVariable name="Email__UserName" value="reports@critiqsolutions.com" />
    <environmentVariable name="Email__Password" value="..." />
    <environmentVariable name="Seed__AdminEmail" value="you@critiqsolutions.com" />
    <environmentVariable name="Seed__AdminPassword" value="first-run-only" />
  </environmentVariables>
</aspNetCore>
```

After the first successful start, sign in, then remove the two `Seed__` lines.
Keep a copy of the server `web.config` outside the publish folder so a re-publish doesn't overwrite it,
or re-add the variables after each publish.

## Keeping background jobs running

Shared IIS hosting stops idle app pools. The portal's monthly-draft job catches up the next
time the app wakes, so nothing is lost, but to keep it prompt, point a free uptime monitor at
`https://insights.critiqsolutions.com/Account/Login` every 15 minutes.
