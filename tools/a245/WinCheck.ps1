#requires -Version 5.1
# From the extracted game folder: powershell.exe -NoProfile -File .\WinCheck.ps1
# The fixed step drives the simulation only. FPS uses 96 elapsed wall-clock samples.
[CmdletBinding()]
param()

function Read-FleetSample {
    param([string]$Text, [int]$Ships)
    if ($Text -match 'ERROR:|Exception:|ObjectDB|SHADER ERROR|still in use at exit' -or
        $Text -notmatch '\[SpaceNext\] A245\b' -or
        $Text -notmatch '\[Capture\] 138 frames complete' -or
        [regex]::Matches($Text, '\[FleetStart\]').Count -ne 1 -or
        $Text -notmatch "\[FleetStart\] initial=$Ships ") {
        throw "Invalid A245 session ($Ships ships)."
    }
    $results = [regex]::Matches($Text, '\[FleetResult\][^\r\n]+')
    if ($results.Count -ne 1) { throw "Missing or repeated fleet result." }
    $fields = @{}
    foreach ($entry in [regex]::Matches($results[0].Value, '(\w+)=(\S+)')) {
        $fields.Add($entry.Groups[1].Value, $entry.Groups[2].Value)
    }
    foreach ($key in 'width','height','count','projectiles','bytes','remaining') {
        if ($fields[$key] -notmatch '^[0-9]+$') { throw "Invalid field $key." }
    }
    if ([int]$fields['width'] -ne 1920 -or [int]$fields['height'] -ne 1080 -or
        [int]$fields['count'] -ne $Ships -or [int]$fields['projectiles'] -lt 1 -or
        [int]$fields['remaining'] -gt $Ships) { throw "Unexpected fleet or resolution." }
    $frames = $fields['frame_us'] -split ','
    if ($frames.Count -ne 96 -or ($frames -notmatch '^[1-9][0-9]*$')) {
        throw "Expected 96 positive frame times."
    }
    $times = [long[]]$frames
    [Array]::Sort($times)
    $mean = ($times | Measure-Object -Average).Average
    [pscustomobject][ordered]@{
        version = 'A245'
        ships = $Ships
        remaining = [int]$fields['remaining']
        peak_projectiles = [int]$fields['projectiles']
        fps = [Math]::Round(1000000.0 / $mean, 3)
        p95_ms = [Math]::Round($times[91] / 1000.0, 2)
        allocated_kib_per_frame = [Math]::Round([long]$fields['bytes'] / (1024.0 * 96), 1)
        mean_60fps = ($mean -le (1000000.0 / 60))
    }
}

# Dot sourcing exposes the parser for deterministic tests without starting the game.
if ($MyInvocation.InvocationName -eq '.') { return }
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
foreach ($name in 'Uzay.exe','Uzay.pck','Grid','data_Uzay_windows_x86_64') {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $name))) {
        throw "Extract the complete A245 package first. Missing $name."
    }
}
$documents = [Environment]::GetFolderPath('MyDocuments')
if (-not $documents) { $documents = $PSScriptRoot }
$stamp = [Guid]::NewGuid().ToString('N')
$csv = Join-Path $documents "Uzay-A245-1080p-$stamp.csv"
$rows = foreach ($n in 10,25,50,100) {
    Write-Host "A245 | $n ships | 1920 x 1080 | 36 warm-up + 96 measured frames"
    $log = Join-Path ([IO.Path]::GetTempPath()) "Uzay-$stamp-$n.log"
    $start = [Diagnostics.ProcessStartInfo]::new()
    $start.WorkingDirectory = $PSScriptRoot
    $start.FileName = Join-Path $PSScriptRoot 'Uzay.exe'
    $start.UseShellExecute = $false
    $start.Arguments = "--log-file `"$log`" --rendering-method gl_compatibility --resolution 1920x1080 --windowed --disable-vsync --fixed-fps 60 --quit-after 139 -- --capture-frames=138 --no-hdr --win=1920x1080 --autopilot --fleet-trial=$n --perf-log"
    $game = [Diagnostics.Process]::Start($start)
    try {
        if (-not $game.WaitForExit(240000)) {
            $game.Kill()
            $game.WaitForExit()
            throw "Timeout for $n ships."
        }
        if ($game.ExitCode -ne 0) { throw "Game stopped with exit code $($game.ExitCode)." }
        Read-FleetSample -Text ([IO.File]::ReadAllText($log)) -Ships $n
    } finally {
        $game.Dispose()
        if ([IO.File]::Exists($log)) { [IO.File]::Delete($log) }
    }
}
$rows | Export-Csv -LiteralPath $csv -NoTypeInformation -NoClobber -Encoding UTF8
$rows | Format-Table ships, fps, p95_ms, peak_projectiles, mean_60fps -AutoSize
Write-Host "CSV $csv"
