[CmdletBinding()]
param(
    [string]$Editor = "C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe",
    [switch]$BuildWindows,
    [switch]$BuildReview,
    [switch]$CircuitScreens
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path -LiteralPath $Editor -PathType Leaf)) { throw "Provide the Unity.exe path using -Editor." }

function Invoke-ConvoyEditor([string]$Method,[string]$LogName,[string]$Success,[switch]$Play) {
    $log = Join-Path $root "Logs\$LogName.log"
    $cli = "-batchmode -force-d3d11 -projectPath `"$root`" -logFile `"$log`" -executeMethod LastConvoy.Editor.$Method"
    if (-not $Play) { $cli += " -quit" }
    if ($Play -and $CircuitScreens) { $cli += " -circuitScreens" }
    # Wait for the editor process itself. Roslyn can leave a persistent compiler
    # server running after the batch editor has written its result and exited.
    $process = Start-Process -FilePath $Editor -ArgumentList $cli -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    $lines = Get-Content -LiteralPath $log -Encoding UTF8
    $lines | Where-Object { $_ -match '^\[(PlayCheck|Actions|Bullets)\]|^Route 07 OK|^Windows player built|^Build Finished' }
    if ($process.ExitCode -ne 0 -or -not ($lines -match $Success) -or
        ($lines -match '^\[PlayCheck\] (SKIP|FAIL)|^\w+Exception:|error CS\d+')) {
        throw "Unity validation failed. See $log"
    }
}

Push-Location $root
try {
    New-Item -ItemType Directory -Path (Join-Path $root "Logs") -Force | Out-Null
    & node "Tools/MissionTest/reference.cjs"
    if ($LASTEXITCODE -ne 0) { throw "Could not sample the original rig." }
    Invoke-ConvoyEditor "FarmPlayCheck.Run" "Route07-Play" "^\[PlayCheck\] PASS" -Play
    if ($BuildWindows) { Invoke-ConvoyEditor "FarmBuild.Windows" "Route07-Windows" "^Windows player built" }
    if ($BuildReview) { Invoke-ConvoyEditor "FarmBuild.Review" "Route07-Review" "^Windows player built" }
}
finally { Pop-Location }
