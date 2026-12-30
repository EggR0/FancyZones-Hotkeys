param(
    [Parameter(Mandatory = $true)]
    [string]$ExecutablePath,

    [int]$ProbeMilliseconds = 5000
)

$ErrorActionPreference = 'Stop'
$workingDirectory = [System.IO.Path]::GetDirectoryName($ExecutablePath)
$stdoutPath = Join-Path $workingDirectory 'onboarding-smoke.stdout.log'
$stderrPath = Join-Path $workingDirectory 'onboarding-smoke.stderr.log'

Remove-Item -LiteralPath $stdoutPath, $stderrPath -Force -ErrorAction SilentlyContinue
$process = Start-Process `
    -FilePath $ExecutablePath `
    -WorkingDirectory $workingDirectory `
    -PassThru `
    -RedirectStandardOutput $stdoutPath `
    -RedirectStandardError $stderrPath

try {
    Start-Sleep -Milliseconds $ProbeMilliseconds

    $stdout = if (Test-Path -LiteralPath $stdoutPath) { Get-Content -Raw $stdoutPath } else { '' }
    $stderr = if (Test-Path -LiteralPath $stderrPath) { Get-Content -Raw $stderrPath } else { '' }
    if ($process.HasExited -or $stderr -match 'Unhandled exception') {
        if (-not $process.HasExited) {
            Stop-Process -Id $process.Id -Force
        }
        Start-Sleep -Milliseconds 100
        $stdout = if (Test-Path -LiteralPath $stdoutPath) { Get-Content -Raw $stdoutPath } else { $stdout }
        $stderr = if (Test-Path -LiteralPath $stderrPath) { Get-Content -Raw $stderrPath } else { $stderr }
        Set-Content -LiteralPath $stdoutPath -Value $stdout
        Set-Content -LiteralPath $stderrPath -Value $stderr
        throw "Onboarding smoke test failed: process exited with code $($process.ExitCode).`nSTDOUT:`n$stdout`nSTDERR:`n$stderr"
    }

    Write-Output "Onboarding smoke test passed: process $($process.Id) remained running for $ProbeMilliseconds ms."
}
finally {
    if (-not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
    }
}
