param(
    [Parameter(Mandatory = $true)]
    [string]$RepositoryRoot
)

$ErrorActionPreference = 'Stop'

$setupPath = Join-Path $RepositoryRoot 'setup.iss'
$buildPath = Join-Path $RepositoryRoot 'build.ps1'
$iconPath = Join-Path $RepositoryRoot 'src\FancyZonesHotkeys\Resources\AppIcon.png'

$setupContent = Get-Content -LiteralPath $setupPath -Raw
$buildContent = Get-Content -LiteralPath $buildPath -Raw

if ($setupContent -notmatch 'Source:\s*"dist\\AppIcon\.png"') {
    throw 'Packaging consistency test failed: setup.iss does not reference dist\AppIcon.png.'
}

if ($buildContent -notmatch 'Copy-Item\s+\(Join-Path \$ProjectDir "Resources\\AppIcon\.png"\) \$PublishDir') {
    throw 'Packaging consistency test failed: build.ps1 does not copy Resources\AppIcon.png into the publish directory.'
}

if (-not (Test-Path -LiteralPath $iconPath)) {
    throw "Packaging consistency test failed: source icon is missing at $iconPath."
}

Write-Output 'Packaging consistency test passed: setup.iss, build.ps1, and AppIcon.png are aligned.'
