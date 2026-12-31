$ErrorActionPreference = 'Stop'

$ProjectDir = Join-Path $PSScriptRoot "src\FancyZonesHotkeys"
$ProjectFile = Join-Path $ProjectDir "FancyZonesHotkeys.csproj"
$PublishDir = Join-Path $PSScriptRoot "dist"
$Version = ([xml](Get-Content -LiteralPath $ProjectFile -Raw)).Project.PropertyGroup.Version
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Expected a three-part release version." }

$DotnetCandidates = @(
    (Join-Path $env:LOCALAPPDATA "Microsoft\dotnet\dotnet.exe"),
    (Get-Command dotnet.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source),
    (Join-Path $env:ProgramFiles "dotnet\dotnet.exe")
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -Unique
$DotnetPath = $DotnetCandidates | Select-Object -First 1

if (-not $DotnetPath) {
    throw "A .NET SDK installation was not found. Install the .NET 10 SDK before building."
}

if (Test-Path $PublishDir) {
    Remove-Item -Recurse -Force $PublishDir
}
New-Item -ItemType Directory -Path $PublishDir | Out-Null

Write-Host "Publishing FancyZonesHotkeys (v$Version, .NET 10.0, self-contained, single-file) ..."

& $DotnetPath publish $ProjectFile -c Release -r win-x64 --self-contained true -o $PublishDir
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

Write-Host "Copying presets.yaml and presets_kr.yaml to output directory..."
Copy-Item (Join-Path $PSScriptRoot "presets.yaml") $PublishDir
Copy-Item (Join-Path $PSScriptRoot "presets_kr.yaml") $PublishDir
Copy-Item (Join-Path $ProjectDir "Resources\AppIcon.png") $PublishDir

$IsccCandidates = @(
    (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe"),
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
    (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe")
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -Unique
$IsccPath = $IsccCandidates | Select-Object -First 1

if (-not $IsccPath) {
    throw "Inno Setup 6 (ISCC.exe) was not found. Install it before building the installer."
}

Write-Host "Building installer with Inno Setup ..."
& $IsccPath (Join-Path $PSScriptRoot "setup.iss")
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup compilation failed with exit code $LASTEXITCODE."
}

$SetupPath = Join-Path $PublishDir "FancyZonesHotkeys_Setup_v$Version.exe"
$PortablePath = Join-Path $PublishDir "FancyZonesHotkeys_Portable_v$Version.zip"
$PortableFiles = @(
    (Join-Path $PublishDir "FancyZonesHotkeys.exe"),
    (Join-Path $PublishDir "AppIcon.png"),
    (Join-Path $PublishDir "presets.yaml"),
    (Join-Path $PublishDir "presets_kr.yaml"),
    (Join-Path $PSScriptRoot "README.md"),
    (Join-Path $PSScriptRoot "README_kr.md"),
    (Join-Path $PSScriptRoot "LICENSE"),
    (Join-Path $PSScriptRoot "THIRD-PARTY-NOTICES.md")
)
foreach ($Binary in @($SetupPath, $PortableFiles[0])) {
    $FileVersion = (Get-Item -LiteralPath $Binary).VersionInfo.FileVersion.Trim()
    if ($FileVersion -ne "$Version.0") { throw "Unexpected version $FileVersion for $Binary." }
}
# Only ship the release files above, never the whole output directory.
Compress-Archive -LiteralPath $PortableFiles -DestinationPath $PortablePath -CompressionLevel Optimal
Get-FileHash -LiteralPath $SetupPath,$PortablePath -Algorithm SHA256 | ForEach-Object {
    "{0}  {1}" -f $_.Hash.ToLowerInvariant(), (Split-Path -Leaf $_.Path)
} | Set-Content -LiteralPath (Join-Path $PublishDir "SHA256SUMS.txt") -Encoding ASCII
Write-Host "Build finished. Output in '$PublishDir'."
