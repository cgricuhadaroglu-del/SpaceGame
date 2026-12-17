"""Exercise the Windows fleet report parser on PowerShell 5.1 or 7."""
import shutil
import subprocess
import unittest
from pathlib import Path

SHELL = shutil.which("pwsh") or shutil.which("powershell")
SOURCE = Path(__file__).resolve().parent
SCRIPT = SOURCE / "WinCheck.ps1"
if not SCRIPT.exists():
    SCRIPT = SOURCE.parent / "WinCheck.ps1"


@unittest.skipUnless(SHELL, "PowerShell 5.1 or 7 required")
class WindowsFleetCheck(unittest.TestCase):
    def test_fleet_report(self):
        script = r"""
        $ErrorActionPreference = 'Stop'
        . ./WinCheck.ps1
        $samples = ((96..1 | ForEach-Object {$_ * 1000}) -join ',')
        $good = "[SpaceNext] A245`n[FleetStart] initial=10 window=(1920, 1080)`n[FleetResult] count=10 width=1920 height=1080 remaining=9 projectiles=3 bytes=98304 frame_us=$samples`n[Capture] 138 frames complete"
        $m = Read-FleetSample $good 10
        if ($m.fps -ne 20.619 -or $m.p95_ms -ne 92 -or $m.mean_60fps -or $m.allocated_kib_per_frame -ne 1) { throw 'Bad timing' }
        $bad = @($good.Replace('1920','800'), $good.Replace('10 ','50 '), $good.Replace('96000,',''), $good.Replace('96000,','0,'), $good.Replace('projectiles=3','projectiles=0'), $good.Replace('A245','A235'), "$good`nERROR: exit", "$good`n$good")
        foreach ($log in $bad) {
            try { Read-FleetSample $log 10; $accepted = $true } catch { $accepted = $false }
            if ($accepted) { throw 'Accepted bad log' }
        }
        """
        subprocess.run([SHELL, "-NoProfile", "-NonInteractive", "-Command", script],
                       cwd=SCRIPT.parent, check=True, timeout=30)


if __name__ == "__main__":
    unittest.main()
