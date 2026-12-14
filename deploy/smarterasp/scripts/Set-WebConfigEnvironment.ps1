<#
.SYNOPSIS
    Writes environment variables into the <aspNetCore> element of a published web.config.

.DESCRIPTION
    Used by the deploy workflow so server secrets live in GitHub environment secrets instead of
    a hand-edited web.config on the server. Settings come as KEY=VALUE lines (blank lines and
    lines starting with # are ignored). Existing variables with the same name are replaced.

.EXAMPLE
    ./Set-WebConfigEnvironment.ps1 -WebConfig publish/web.config -AspNetCoreEnvironment Production -Settings $env:APP_SETTINGS
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $WebConfig,
    [Parameter(Mandatory)] [string] $AspNetCoreEnvironment,
    [string] $Settings = '',
    # Turns on ASP.NET Core Module stdout logging to App_Data\logs, for diagnosing startup failures.
    [switch] $StdoutLog
)

$ErrorActionPreference = 'Stop'

$values = [ordered]@{ 'ASPNETCORE_ENVIRONMENT' = $AspNetCoreEnvironment }
foreach ($line in ($Settings -split "`r?`n")) {
    $trimmed = $line.Trim()
    if ($trimmed -eq '' -or $trimmed.StartsWith('#')) { continue }
    $eq = $trimmed.IndexOf('=')
    if ($eq -lt 1) { throw "Setting line is not KEY=VALUE (value hidden): '$($trimmed.Split('=')[0])...'" }
    $values[$trimmed.Substring(0, $eq).Trim()] = $trimmed.Substring($eq + 1)
}

$path = (Resolve-Path $WebConfig).Path
[xml] $xml = Get-Content -LiteralPath $path -Raw
$aspNetCore = $xml.SelectSingleNode('//aspNetCore')
if (-not $aspNetCore) { throw "No <aspNetCore> element in $path" }

$envNode = $aspNetCore.SelectSingleNode('environmentVariables')
if (-not $envNode) {
    $envNode = $xml.CreateElement('environmentVariables')
    [void] $aspNetCore.AppendChild($envNode)
}

foreach ($name in $values.Keys) {
    foreach ($existing in @($envNode.SelectNodes("environmentVariable[@name='$name']"))) {
        [void] $envNode.RemoveChild($existing)
    }
    $node = $xml.CreateElement('environmentVariable')
    $node.SetAttribute('name', $name)
    $node.SetAttribute('value', $values[$name])   # SetAttribute handles XML escaping
    [void] $envNode.AppendChild($node)
}

if ($StdoutLog) {
    $aspNetCore.SetAttribute('stdoutLogEnabled', 'true')
    $aspNetCore.SetAttribute('stdoutLogFile', '.\App_Data\logs\stdout')
    Write-Host 'web.config: stdout logging on (App_Data\logs). Turn it off again after diagnosing.'
}

$xml.Save($path)
Write-Host "web.config: set $($values.Count) environment variable(s): $(@($values.Keys) -join ', ')"
