<#
.SYNOPSIS
    Creates or updates a client website in Matomo from a JSON definition: the site,
    its goals and its internal scheduled email reports. Safe to run repeatedly.

.DESCRIPTION
    Requires PowerShell 7+ (Windows: winget install Microsoft.PowerShell; macOS: brew install powershell).
    Uses the Matomo HTTP API with a super user token. The token is sent as a POST
    field, never in the URL.

.PARAMETER MatomoUrl
    Root URL of Matomo, e.g. https://analytics.critiqsolutions.com/

.PARAMETER Token
    token_auth of a Matomo super user (Administration > Personal > Security).
    Defaults to the MATOMO_TOKEN environment variable.

.PARAMETER SiteFile
    Path to a client definition, e.g. clients/baltimore-carnival/analytics.json

.PARAMETER AdditionalUrls
    Extra URLs to allow for this site, e.g. http://localhost:5000 when testing the
    client's app on your own computer against a local Matomo.

.PARAMETER ConfigurePrivacy
    Also apply the instance-wide privacy defaults (2-byte IP anonymization and
    forced cookieless tracking). Run this once per Matomo install. Raw-log
    retention needs your password, so set it in the UI (see deploy/matomo/README.md).

.EXAMPLE
    $env:MATOMO_TOKEN = '...'
    ./Provision-MatomoSite.ps1 -MatomoUrl https://analytics.critiqsolutions.com/ `
        -SiteFile ../../../clients/baltimore-carnival/analytics.json -ConfigurePrivacy
#>
#Requires -Version 7.0
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)] [string] $MatomoUrl,
    [string] $Token = $env:MATOMO_TOKEN,
    [Parameter(Mandatory)] [string] $SiteFile,
    [string[]] $AdditionalUrls = @(),
    [switch] $ConfigurePrivacy
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Token)) { throw 'Pass -Token or set MATOMO_TOKEN.' }
$endpoint = $MatomoUrl.TrimEnd('/') + '/index.php'
$site = Get-Content -Raw -Path $SiteFile | ConvertFrom-Json
$allUrls = @($site.urls) + @($AdditionalUrls) | Select-Object -Unique

function Invoke-Matomo {
    param([string] $Method, [hashtable] $Params = @{})
    $body = @{ module = 'API'; method = $Method; format = 'JSON'; token_auth = $Token }
    foreach ($key in $Params.Keys) { $body[$key] = $Params[$key] }
    $result = Invoke-RestMethod -Uri $endpoint -Method Post -Body $body
    if ($result -is [pscustomobject] -and $result.result -eq 'error') {
        throw "Matomo $Method failed: $($result.message)"
    }
    return $result
}

function Add-ArrayParams {
    # Matomo reads PHP-style arrays: name[0]=a&name[1]=b, or name[key]=value.
    param([hashtable] $Target, [string] $Name, $Values)
    if ($Values -is [hashtable]) {
        foreach ($k in $Values.Keys) { $Target["$Name[$k]"] = $Values[$k] }
    } else {
        $i = 0
        foreach ($v in @($Values)) { $Target["$Name[$i]"] = $v; $i++ }
    }
}

function ConvertTo-MatomoBool([bool] $Value) { if ($Value) { '1' } else { '0' } }

# 1. Site --------------------------------------------------------------------
$siteId = $null
foreach ($url in $site.urls) {
    $found = @(Invoke-Matomo 'SitesManager.getSitesIdFromSiteUrl' @{ url = $url })
    if ($found.Count -gt 0 -and $found[0].idsite) { $siteId = [int]$found[0].idsite; break }
}

if ($null -eq $siteId) {
    if ($PSCmdlet.ShouldProcess($site.siteName, 'Create Matomo site')) {
        $p = @{ siteName = $site.siteName; timezone = $site.timezone; currency = $site.currency; ecommerce = '0'; excludeUnknownUrls = '1' }
        Add-ArrayParams $p 'urls' $allUrls
        $created = Invoke-Matomo 'SitesManager.addSite' $p
        $siteId = [int]($created.value ?? $created)
        Write-Host "Created site '$($site.siteName)' with ID $siteId"
    }
} else {
    Write-Host "Site '$($site.siteName)' already exists with ID $siteId"
    if ($AdditionalUrls.Count -gt 0 -and $PSCmdlet.ShouldProcess($site.siteName, 'Add URLs')) {
        $p = @{ idSite = $siteId }
        Add-ArrayParams $p 'urls' $AdditionalUrls
        Invoke-Matomo 'SitesManager.addSiteAliasUrls' $p | Out-Null
        Write-Host "Added URLs: $($AdditionalUrls -join ', ')"
    }
}

# 2. Goals -------------------------------------------------------------------
$existingGoals = @(Invoke-Matomo 'Goals.getGoals' @{ idSite = $siteId }) |
    ForEach-Object { if ($_ -is [pscustomobject] -and $_.PSObject.Properties['name']) { $_ } else { $_.PSObject.Properties.Value } } |
    ForEach-Object { $_.name }

foreach ($goal in $site.goals) {
    if ($existingGoals -contains $goal.name) { Write-Host "Goal '$($goal.name)' exists"; continue }
    if ($PSCmdlet.ShouldProcess($goal.name, 'Create goal')) {
        Invoke-Matomo 'Goals.addGoal' @{
            idSite = $siteId; name = $goal.name; description = ($goal.description ?? '')
            matchAttribute = $goal.matchAttribute; pattern = $goal.pattern; patternType = $goal.patternType
            caseSensitive = '0'; allowMultipleConversionsPerVisit = (ConvertTo-MatomoBool $goal.allowMultiple)
        } | Out-Null
        Write-Host "Created goal '$($goal.name)'"
    }
}

# 3. Internal scheduled reports ----------------------------------------------
$existingReports = @(Invoke-Matomo 'ScheduledReports.getReports' @{ idSite = $siteId }) | ForEach-Object { $_.description }
foreach ($report in $site.scheduledReports) {
    if ($existingReports -contains $report.description) { Write-Host "Report '$($report.description)' exists"; continue }
    if ($PSCmdlet.ShouldProcess($report.description, 'Create scheduled report')) {
        $p = @{
            idSite = $siteId; description = $report.description; period = $report.period; periodParam = $report.period
            hour = $report.hour; reportType = 'email'; reportFormat = $report.format
        }
        Add-ArrayParams $p 'reports' $report.reports
        Add-ArrayParams $p 'parameters' @{ displayFormat = '3'; emailMe = '0'; evolutionGraph = '1' }
        Add-ArrayParams $p 'parameters[additionalEmails]' $report.recipients
        Invoke-Matomo 'ScheduledReports.addReport' $p | Out-Null
        Write-Host "Created scheduled report '$($report.description)' -> $($report.recipients -join ', ')"
    }
}

# 4. Instance-wide privacy defaults (once per install) -----------------------
if ($ConfigurePrivacy -and $PSCmdlet.ShouldProcess('Matomo', 'Apply privacy defaults')) {
    Invoke-Matomo 'PrivacyManager.setAnonymizeIpSettings' @{
        anonymizeIPEnable = '1'; ipAddressMaskLength = '2'; useAnonymizedIpForVisitEnrichment = '1'
        anonymizeUserId = '1'; anonymizeOrderId = '0'; anonymizeReferrer = 'exclude_query'
        forceCookielessTracking = '1'
    } | Out-Null
    Write-Host 'Applied privacy defaults: 2-byte IP anonymization and forced cookieless tracking.'
    Write-Host 'Now set raw-log deletion in Administration > Privacy > Anonymize data (it asks for your password).'
}

Write-Host ''
Write-Host "Done. Matomo site ID: $siteId"
Write-Host "Client site config:  `"CritiqAnalytics`": { `"SiteId`": $siteId, `"TrackerUrl`": `"$($MatomoUrl.TrimEnd('/'))/`" }"
