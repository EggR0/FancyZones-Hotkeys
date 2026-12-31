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

$project = [xml](Get-Content -LiteralPath (Join-Path $RepositoryRoot 'src\FancyZonesHotkeys\FancyZonesHotkeys.csproj') -Raw)
$version = $project.Project.PropertyGroup.Version
if (!$setupContent.Contains('#define ReleaseVersion "' + $version + '"') -or
    $project.Project.PropertyGroup.FileVersion -ne "$version.0" -or
    $project.Project.PropertyGroup.AssemblyVersion -ne "$version.0") {
    throw 'Installer and application version mismatch.'
}
if ($setupContent -notmatch 'Source: "dist\\presets\.yaml"; DestDir: "\{app\}"; Flags: onlyifdoesntexist') {
    throw 'Upgrades must preserve the existing presets.yaml.'
}
Write-Output "Packaging consistency passed for $version."
