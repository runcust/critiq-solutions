# Test CRITIQ Insights on your computer

There are two ways to test, depending on how far you want to go.

| | What you get | Needs |
| --- | --- | --- |
| **A. Portal with sample data** (5 minutes) | The full Insights portal (dashboard, reports, review workflow, email preview) with realistic made-up numbers | .NET 10 SDK |
| **B. Full stack** (20 minutes) | A real Matomo, a test carnival page whose clicks you can watch arrive, and the portal reading that real data | .NET 10 SDK and Docker Desktop |

## Get the code

```bash
git clone https://github.com/runcust/critiq-solutions.git
cd critiq-solutions
git checkout claude/project-thread-hfewpx   # until the pull request is merged
```

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`brew install --cask dotnet-sdk` on a Mac) and check it with `dotnet --version`.

## A. Portal with sample data

```bash
cd src/Analytics/Critiq.Analytics.Portal
dotnet run --launch-profile http
```

Open <http://localhost:5011> and sign in with `admin@critiqsolutions.local` / `ChangeMe-Local-Only-123`.
A blue banner confirms you're on sample data. Things to try:

1. **Dashboard**: switch periods (last 7/30/90 days, last month, custom dates).
2. **Client reports → New report**: create a draft for last month, write a summary, **Submit for review**, then **Approve**.
3. **Preview client email**, then **Send report now**. Nothing is really sent: the email is saved as an `.eml` file in
   `src/Analytics/Critiq.Analytics.Portal/App_Data/mail-pickup/`. Double-click it to open it in Mail.
4. **Team**: add an analyst, sign in as them in a private window, and check they can't approve.
5. **Client sites**: edit the recipients.

Stop with `Ctrl+C`. To start over, delete `App_Data/insights-dev.db`.

## B. Full stack with a real Matomo

1. Install [Docker Desktop](https://www.docker.com/products/docker-desktop/) and start it.
2. From the repo root:
   ```bash
   docker compose -f deploy/local/docker-compose.yml up -d
   ```
3. Open <http://localhost:8080> and click through the Matomo installer. The database fields are filled in.
   - Create a super user (any email and password; it's only local).
   - For the first website use name **Carnival test**, URL **http://localhost:8081**, time zone **New York**. It gets site ID **1**.
   - Skip the tracking code screen.
4. In Matomo: **Administration → Plugins → Manage Themes** → activate **CritiqTheme** to see the brand.
5. Open the test page at <http://localhost:8081> (in a normal window with ad blockers off) and click the
   ticket, donate and vendor buttons. Then check **Visitors → Real-time** and **Behaviour → Events** in Matomo.
6. Optional: create the goals and internal email reports with the provisioning script (PowerShell 7):
   ```bash
   pwsh deploy/matomo/provisioning/Provision-MatomoSite.ps1 -MatomoUrl http://localhost:8080/ -Token <token> \
     -SiteFile clients/baltimore-carnival/analytics.json -ConfigurePrivacy
   ```
   (It matches sites by URL, so it creates a second site for baltimorecarnival.org. For the test page, add goals by hand
   under **Goals → Manage** with "Event category is exactly Tickets", or copy the JSON and change the URL to http://localhost:8081.)
7. Create an API token: **Administration → Personal → Security → Create new token**.
8. Run the portal against it:
   ```bash
   cd src/Analytics/Critiq.Analytics.Portal
   dotnet run --launch-profile http -- --Matomo:UseSampleData=false --Matomo:BaseUrl=http://localhost:8080/ --Matomo:TokenAuth=<token>
   ```
   Then **Client sites → Add a site** and choose Matomo site 1. The dashboard now shows your real test clicks.
   The preset periods end *yesterday*, so to see clicks from today choose **Custom** with today as the end date.

Stop everything with `docker compose -f deploy/local/docker-compose.yml down` (add `-v` to delete the local Matomo data).
