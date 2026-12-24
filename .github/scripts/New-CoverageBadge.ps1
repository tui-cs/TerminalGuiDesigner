param(
    [Parameter(Mandatory)]
    [string] $OutputPath,
    [string] $ResultsDirectory = 'tests/TestResults'
)

$ErrorActionPreference = 'Stop'
$reports = @(Get-ChildItem -Path "$ResultsDirectory/*/coverage.opencover.xml" -File)
if ($reports.Count -ne 1) {
    throw "Expected one OpenCover report in $ResultsDirectory, found $($reports.Count)."
}

# Use the session total, not a module or class summary.
$summary = Select-Xml -LiteralPath $reports[0].FullName -XPath '/CoverageSession/Summary'
$coverage = $summary.Node.sequenceCoverage
if ($coverage -notmatch '^[0-9]+(\.[0-9]+)?$' -or [decimal]$coverage -gt 100) {
    throw "Invalid OpenCover sequence coverage '$coverage'."
}

$badge = @{
    schemaVersion = 1
    label = 'Unit Test Coverage'
    message = "$coverage%"
    color = 'brightgreen'
}

# The Gist API expects the Shields endpoint JSON as the file's string content.
$request = @{ files = @{ 'code-coverage.json' = @{ content = ($badge | ConvertTo-Json -Compress) } } }
$request | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $OutputPath -Encoding utf8NoBOM
Write-Host "Unit test coverage: $coverage%"
