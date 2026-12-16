# Windows PowerShell 5.1
param(
    [switch]$Extended,
    [switch]$RealTime,
    [ValidateRange(1,5)][int]$Rounds = 2,
    [ValidateRange(100,3000)][int]$Samples = 600
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

function Measure-SpaceFrames([double[]]$Times) {
    $sorted = @($Times | Sort-Object { [double]$_ })
    $n = $sorted.Count
    if ($n -lt 100 -or $sorted[0] -le 0) { throw 'Gecersiz kare araligi.' }
    $k = [int][Math]::Ceiling($n / 100.0)
    $slowest = @($sorted | Select-Object -Last $k)
    $avgUs = ($Times | Measure-Object -Average).Average
    $slowUs = ($slowest | Measure-Object -Average).Average
    return [pscustomobject][ordered]@{
        frames = $n
        fps = [Math]::Round(1000000.0 / $avgUs, 2)
        low1fps = [Math]::Round(1000000.0 / $slowUs, 2)
        p95ms = $sorted[([int][Math]::Ceiling(0.95 * $n) - 1)] / 1000.0
        p99ms = $sorted[([int][Math]::Ceiling(0.99 * $n) - 1)] / 1000.0
        maxMs = $sorted[-1] / 1000.0
        gt33ms = @($Times | Where-Object { $_ -gt (1000000.0 / 30) }).Count
        gt50ms = @($Times | Where-Object { $_ -gt 50000 }).Count
        gt100ms = @($Times | Where-Object { $_ -gt 100000 }).Count
    }
}
# Deterministic arithmetic check before extraction.
$test = @(1..99 | ForEach-Object { 10000.0 })
$test += 110000.0
$check = Measure-SpaceFrames $test
if ($check.fps -ne 90.91 -or $check.low1fps -ne 9.09 -or $check.p95ms -ne 10 -or $check.p99ms -ne 10 -or $check.maxMs -ne 110 -or $check.gt33ms -ne 1 -or $check.gt50ms -ne 1 -or $check.gt100ms -ne 1) {
    throw 'Kare suresi hesaplamasi dogrulanamadi.'
}

$archive = 'SpaceGame-A195-RC6-Win64.zip'
$zip = Join-Path $PSScriptRoot $archive
if (!(Test-Path -LiteralPath $zip -PathType Leaf)) { $zip = Join-Path (Split-Path -Parent $PSScriptRoot) $archive }
if (!(Test-Path -LiteralPath $zip -PathType Leaf)) { throw "Windows klasorune $archive dosyasini kopyalayin." }
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
if ($hash -ne 'e973287fe45ba8ec39800c8d971fe4dba10041ea0cbb7f72c86f13484356078d') { throw 'Beklenmeyen ZIP dosyasi. A195 RC6 paketini kontrol edin.' }
$probe = (Join-Path $PSScriptRoot 'Probe.gd').Replace('\','/')
if (!(Test-Path -LiteralPath $probe -PathType Leaf)) { throw 'Probe.gd bulunamadi.' }
$sessionName = 'SpacePerf-' + [guid]::NewGuid().ToString('N')
$dir = Join-Path $PSScriptRoot $sessionName
Write-Host "A195 RC6 - $dir"
Expand-Archive -LiteralPath $zip -DestinationPath $dir
foreach ($file in @('Uzay.exe','Uzay.pck','data_Uzay_windows_x86_64\Uzay.dll')) {
    if (!(Test-Path -LiteralPath (Join-Path $dir $file) -PathType Leaf)) { throw "Eksik dosya $file" }
}
$exe = Join-Path $dir 'Uzay.exe'
$raw = Join-Path $dir 'samples.json'
$scenes = [ordered]@{ Ucus = '--zoom=1'; Filo = '--bigbattle-demo --bigbattle-cam --zoom2=1' }
if ($Extended) {
    foreach ($n in @(30,60,100,200,500)) { $scenes["Sistem$n"] = "--stress=$($n-5) --zoom=1" }
}
$pool = @{}
$runs = @()
$clockOption = '--fixed-fps 24'
$fixedHz = 24
if ($RealTime) { $clockOption = ''; $fixedHz = 0 }
$gpu = ''
foreach ($label in $scenes.Keys) { $pool[$label] = @() }
for ($round = 1; $round -le $Rounds; $round++) {
    $order = @($scenes.Keys)
    if ($round % 2 -eq 0) { [array]::Reverse($order) }
    foreach ($label in $order) {
        $id = "$label-$round"
        Write-Host "Tur $round / $Rounds - $label"
        $cfg = '[application]',('config/name="'+$sessionName+'-'+$id+'"'),'config/use_custom_user_dir=false','[autoload]',('SpacePerf="*'+$probe+'"')
        [IO.File]::WriteAllLines((Join-Path $dir 'override.cfg'),[string[]]$cfg,(New-Object System.Text.UTF8Encoding($false)))
        if (Test-Path -LiteralPath $raw) { throw "Eski olcum dosyasi bulundu $raw" }
        $log = "$id.log"
        $options = $scenes[$label]
        $param = "--log-file $log --windowed --resolution 1280x720 --disable-vsync $clockOption --quit-after $($Samples+1500) -- --autopilot --perf-log --bench-write --bench-samples=$Samples $options"
        $proc = Start-Process -FilePath $exe -WorkingDirectory $dir -ArgumentList $param -PassThru
        $null = $proc.Handle
        if (!$proc.WaitForExit(600000)) { throw "Zaman asimi. Oyun penceresini kontrol edin. $log" }
        if ($proc.ExitCode -ne 0) { throw "Cikis kodu $($proc.ExitCode). $log" }
        $lines = Get-Content -LiteralPath (Join-Path $dir $log) -Encoding UTF8
        if (@($lines -match '^FPS_COMPLETE ').Count -ne 1 -or !($lines -match 'A195 RC6') -or ($lines -match 'ERROR:|Unhandled exception|leaked at exit')) { throw "Gunlugu inceleyin $log" }
        $data = Get-Content -LiteralPath $raw -Encoding UTF8 -Raw | ConvertFrom-Json
        if ($data.us.Count -ne $Samples -or $data.draws.Count -ne $Samples -or $data.warm -ne 35 -or $data.size -ne '(1280, 720)') { throw "Kare sayisi veya cozunurluk uyusmuyor. $log" }
        if ($data.platform -ne 'Windows' -or !$data.gpu -or ($data.draws | Measure-Object -Sum).Sum -le 0) { throw "Grafik ciktisi dogrulanamadi. $log" }
        if ($gpu -and $gpu -ne $data.gpu) { throw "Grafik bagdastiricisi degisti. $log" }
        $gpu = $data.gpu
        if ($data.inactive -gt 0) { Write-Warning "Pencere $($data.inactive) kare boyunca arka plandaydi. Testi tekrarlayin." }
        if ($label -match '^Sistem([0-9]+)$' -and $data.initial -ne [int]$Matches[1]) { Write-Warning "Gemi sayisi hedefle uyusmuyor. $label / $($data.initial)" }
        $metrics = Measure-SpaceFrames $data.us
        Move-Item -LiteralPath $raw -Destination (Join-Path $dir "$id.json")
        $pool[$label] += $data.us
        $runs += [pscustomobject][ordered]@{
            scene = $label
            round = $round
            options = $options
            rawFile = "$id.json"
            initialNodes = $data.initial
            endNodes = $data.ending
            inactive = $data.inactive
            metrics = $metrics
        }
        Write-Host "FPS $($metrics.fps) | 1% Low $($metrics.low1fps) | p95 $($metrics.p95ms) ms | >50 ms $($metrics.gt50ms)"
    }
}
$summary = foreach ($label in $scenes.Keys) {
    $metrics = Measure-SpaceFrames $pool[$label]
    $inactive = ($runs | Where-Object { $_.scene -eq $label } | Measure-Object -Property inactive -Sum).Sum
    $metrics | Select-Object @{Name='scene';Expression={$label}},*,@{Name='inactive';Expression={$inactive}}
}
$report = [ordered]@{
    version='A195 RC6'
    zipSHA256=$hash
    gpu=$gpu
    size='1280x720'
    fixedHz=$fixedHz
    warm=35
    samples=$Samples
    rounds=$Rounds
    summary=@($summary)
    runs=$runs
}
$report | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $dir 'Sonuc.json')
$summary | Export-Csv -NoTypeInformation -Encoding UTF8 -UseCulture -LiteralPath (Join-Path $dir 'Ozet.csv')
$summary | Format-Table scene,frames,fps,low1fps,p95ms,p99ms,gt50ms,inactive -AutoSize
Write-Host "$gpu"
Write-Host "Sonuc $dir\Sonuc.json"
Write-Host "Ozet  $dir\Ozet.csv"
