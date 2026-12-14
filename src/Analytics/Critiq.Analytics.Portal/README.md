# CRITIQ Insights portal

Internal web app for the Critiq team, at `https://insights.critiqsolutions.com`:

- **Dashboard**: visits, goals (ticket and donation clicks), events, channels, referrers, top pages
  and devices for any client site and period, read live from Matomo.
- **Client reports**: draft → review → approve → send. The numbers are frozen when the draft is
  created; analysts add a summary, highlights and recommendations; an admin approves; the
  branded email goes to the client's contacts with a blind copy to Critiq.
- **Monthly drafts**: on the 1st (after 6 AM Eastern) a draft for last month is created for each
  site with "monthly draft" on, and the team gets an email.
- **Client sites** and **Team** management (admins).

Only Critiq staff sign in for now. Client logins will come through the shared Critiq Identity Provider (`src/Identity`).

## Run locally

Needs the .NET 10 SDK. Full walkthrough: [`docs/local-testing.md`](../../../docs/local-testing.md). Development uses sample data instead of Matomo (`Matomo:UseSampleData`), SQLite, and writes emails to `App_Data/mail-pickup/*.eml` instead of sending them.

```bash
cd src/Analytics/Critiq.Analytics.Portal
dotnet run --launch-profile http
```

To use a real Matomo instead of sample data:

```bash
dotnet user-secrets set "Matomo:UseSampleData" "false"
dotnet user-secrets set "Matomo:BaseUrl" "https://analytics.critiqsolutions.com/"
dotnet user-secrets set "Matomo:TokenAuth" "<view-only API token>"
```

Sign in at <http://localhost:5011> as `admin@critiqsolutions.local` / `ChangeMe-Local-Only-123`
(from `appsettings.Development.json`, local only).

## Configuration

| Setting | Purpose |
| --- | --- |
| `ConnectionStrings:Portal` | SQL Server connection string (SQLite in Development) |
| `Database:Provider` | `SqlServer` (default) or `Sqlite` |
| `Matomo:BaseUrl`, `Matomo:TokenAuth` | Matomo URL and a **view-only** user's token |
| `Email:*` | SMTP settings for client reports and team notifications |
| `Portal:InternalRecipients` | Critiq addresses notified about new drafts and reviews |
| `Portal:ClientSendBcc`, `Portal:ClientReplyTo` | Internal copy and reply address on client emails |
| `Portal:RequireSecondApprover` | `true` to stop people approving their own reports |
| `Portal:MonthlyDrafts:*` | Turn the monthly draft job on or off and set its hour |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Creates the first admin when there are no users. Remove after first run |

In production, set secrets as environment variables (`Matomo__TokenAuth`, `ConnectionStrings__Portal`,
`Email__Password`, ...). Deployment steps for SmarterASP are in [`deploy/smarterasp`](../../../deploy/smarterasp/README.md).

## Database migrations

Migrations target SQL Server and run automatically at startup. After changing the model:

```bash
dotnet tool restore
dotnet ef migrations add <Name> -p src/Analytics/Critiq.Analytics.Portal -o Data/Migrations
```
