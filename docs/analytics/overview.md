# CRITIQ Insights: how it works

```
Client website ──(cookieless tracking)──► Matomo ──(weekly/monthly email)──► analytics@critiqsolutions.com
                                            │
                                            └─(Reporting API)──► CRITIQ Insights portal
                                                                   │  draft → review → approve
                                                                   └──► branded email to the client
```

1. **Collect**: the client site loads the Matomo tag (`<critiq-analytics />` or the plain snippet)
   with cookies disabled. Ticket, donation and vendor clicks are tagged with `data-track-*`
   attributes and counted as goals.
2. **Internal reports**: Matomo emails a weekly HTML summary and a monthly PDF per client to
   the Critiq team only (set up by `Provision-MatomoSite.ps1` from `clients/<client>/analytics.json`).
3. **Analyze**: Critiq staff use the Insights dashboard to explore any period.
4. **Draft**: on the 1st of each month a draft for last month is created automatically
   (or create one any time from **Client reports → New report**). It freezes the numbers.
5. **Write and review**: an analyst writes the summary, highlights and recommendations,
   plus internal notes the client never sees, then submits it. The team is emailed.
6. **Approve**: an admin reviews it, edits if needed, and approves (or returns it with a comment).
   Turn on `Portal:RequireSecondApprover` so no one approves their own report.
7. **Send**: the admin previews the exact email and sends it to the client contacts on file,
   with a blind copy to Critiq. Every step is recorded in the report's activity log.

## Roles

| Role | Can |
| --- | --- |
| Analyst | View dashboards, create and edit drafts, submit for review |
| Admin | Everything analysts can, plus approve, send, return to draft, manage client sites and the team |

## Setup checklist

1. [Install Matomo on SmarterASP](../../deploy/matomo/README.md).
2. [Provision the client site](../../deploy/matomo/README.md#4-add-client-sites) and note its site ID.
3. [Add tracking to the client website](../../clients/baltimore-carnival/README.md).
4. [Deploy the portal](../../deploy/smarterasp/README.md) and sign in as the seeded admin.
5. Add the team under **Team**, then the client under **Client sites** with its report recipients.
