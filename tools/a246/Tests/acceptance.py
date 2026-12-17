"""Run packaged Godot scenarios in fresh Linux profiles. Does not touch player saves."""
import argparse
import concurrent.futures
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile


# Frame counts use the 24 Hz replay clock. The extra mixer pass is not part of play.
CASES = {
    "case_buy": (76,"--services-demo=6 --prices-demo --trade-trial --case-buy",
        [r"\[CaseBuy\] docked=True slots=1 free=7 cost=30 cases=1"]),
    "case_order": (160,"--title-demo --studio199 --deck200 --design200=cinder --deck-fly --watch-demo --stocks200 --case-trial",
        [r"\[CaseOrder\] head=round_case alloy=1"]),
    "case_press": (465,"--pilot-demo --pilot-factory --pilot-ship=cinder --case-press --clean",
        [r"\[Factory\] .*remaining=1 alloy=1 electronics=0 cases=1",r"\[Factory\] .*remaining=0 alloy=0 electronics=0 cases=2"]),
    "story_log": (76,"--main-story --map-demo --chart-demo --guide-step=14",
        [r"\[Guide\] step=\w+ index=14 target=False gate=False",r"\[GuideLog\] selected=-1 disabled=True caption=.+"]),
    "story_pin": (90,"--main-story --map-demo --chart-demo --nav-selftest",
        [r"\[Guide\] step=m1_signal index=1 target=True gate=False", "NAV marked=True chartClosed=True"]),
    "crew_station": (194,"--pilot-demo --pilot-shift --clean",
        [r"\[Deck\] .*task=4 working=True .*room=laser"]),
    "foundry": (374,"--pilot-demo --pilot-factory --pilot-ship=cinder --clean",
        [r"\[Factory\] .*remaining=3 alloy=1 electronics=0"]),
    "weapon_contacts": (249,"--pilot-demo --pilot-salvo --pilot-exterior --pilot-tour --pilot-signatures",
        [r"SALVO t=6 .*cell=13,4",r"SALVO t=6 .*cell=15,8"]),
    "drydock": (406,"--port-tour --shipyard --station-kind=factory --clean --station-level=1",
        [r"\[Yard\] .*clamp=1\.00 weld=1\.00",r"\[Yard\] .*thrust=1\.00"]),
    "refit": (918, "--port-tour --shipyard --station-kind=refinery --clean --station-level=2",
        [r"PORT refinery berth=3 level=2", r"refit=True clamp=1.00 .*scrap=True inspection=False released=False",
         r"refit=True clamp=1.00 .*scrap=False inspection=True released=False",
         r"refit=True clamp=0.00 .*thrust=1.00 .*released=True"]),
    "three_locks": (48, "--port-tour --shipyard --station-kind=forge --clean --station-level=1",
        [r"PORT forge berth=0 level=1 slots=3"]),
    "production": (55,"--services-demo=6 --prices-demo --trade-trial",
        [r"\[LocalProduction\] station=station_outpost lines=[1-9]\d* good=food .*projected="]),
    "escort": (95,"--fleet-trial=25 --fleet-pass --mixed-wings --maneuvers --tactics-only",
        [r"\[Maneuver\] side=0 .*Cover = [1-9]",r"\[Maneuver\] side=1 .*Standoff = [1-9]"]),
    "tow_buttons": (50,"--watch-trial --watch-return --watch-tow --watch-controls",[r"WatchControls. tow=True reward=480 cleared=True"]),
    "log_buttons": (50,"--watch-trial --watch-return --watch-controls",[r"WatchControls. tow=False reward=360 cleared=True"]),
    "lifeboat": (52,"--watch-trial --watch-extra --watch-tow --watch-site",[r"phase=Lifeboat .*near=False extra=False pay=360"]),
    "recorder": (48,"--watch-trial --watch-extra",[r"phase=Recorder .*near=True extra=False pay=240"]),
    "extra_rescue": (48,"--watch-trial --watch-extra --watch-finish --watch-tow",[r"phase=Rescued .*extra=True pay=480"]),
    "extra_records": (48,"--watch-trial --watch-extra --watch-finish",[r"phase=Published .*extra=True pay=360"]),
    "watch_relay": (49,"--watch-trial",[r"\[WatchTrial\] phase=Relay source=1 near=True"]),
    "watch_site": (52,"--watch-trial --watch-site",[r"\[WatchTrial\] phase=Relay source=1 near=False"]),
    "watch_payroll": (45,"--watch-trial --watch-finish",[r"\[WatchTrial\] phase=Published source=1"]),
    "watch_rescue": (45,"--watch-trial --watch-finish --watch-tow",[r"\[WatchTrial\] phase=Rescued source=1"]),
    "career": (1272, "--save-check --autolog", [r"st=3 .*dock=station_", r"st=31 .*dock=station_",
        r"\[save-check\] yazıldı=True yüklendi=True kredi ([0-9]+) -> \1 konum (<[^>]+>) -> \2"]),
    "jump": (153, "--jump-demo", [r"\[Jump\] from=(\d+) to=(?!\1 )\d+ moved=True"]),
    "rejected": (151, "--jump-demo --outside-gate", [r"\[Jump\] from=(\d+) to=\1 moved=False",
        "rejected without arrival or autosave"]),
    "gate": (90, "--map-demo --gate-demo --chart-demo --nav-selftest", ["NAV marked=True chartClosed=True"]),
    "belt": (90, "--map-demo --chart-demo --chart-belt --nav-selftest", [
        r"fields=[1-9]\d* active=[1-9]\d* target=[1-9]", "NAV marked=True chartClosed=True"]),
    "mine": (320, "--mine-tour --mine-close --mine-collect", [r"fragment t=.* units=[1-9]",
        r"pickup t=.* bonus=[1-9]", r"spawned=1 recovered=True"]),
    "dock": (380, "--port-tour", ["door=0.00 latch=0.00 ship=False", "latch=1.00 ship=True .*cargo=Claw weld=1.00",
        "ship=False transfer=1.00 cargo=Vessel"]),
    "orbit": (165, "--orbit-tour", [r"\[Orbit\] system=.*body=ocean", r"\[Orbit\] t=5\."]),
    "deck": (346, "--title-demo --studio199 --deck200 --deck-fly --studio-loop", [
        "DECK undo door ok=True", "DECK redo decals ok=True", "STUDIO flight=True active=True clean=True",
        r"DECK returned ok=True marks=[1-9]\d* doors=1 cargo=4", "STUDIO returned parts=27 career=False clean=True"]),
    "stock": (260, "--title-demo --studio199 --deck200 --design200=cinder --deck-fly --watch-demo --stocks200",
        ["STOCK transfer=True slots=8", r"STOCK mode=1 sources=[1-9]"]),
    "carry": (396, "--supply-demo --clean --zoom=0", ["SUPPLY delivered=6 cannon=2 laser=2 missile=2"]),
    "tour": (560, "--pilot-demo --pilot-tour", ["allServed=True"]),
    "laser": (212, "--pilot-demo --pilot-range --pilot-exterior --armory=standard --battery=bow",
        [r"weapon=laser ",r"cannons=[1-9]\d* lasers=[1-9]\d* deliveries=[1-9]"]),
    "mixed": (224, "--pilot-demo --pilot-range --pilot-exterior --armory=mixed --battery=bow",
        ["weapon=gatling ", "weapon=missile_rack ", "weapon=cannon_t3 ", r"deliveries=[1-9]"]),
    "fire": (235, "--pilot-demo --pilot-fire", [r"\[FireDrill\] .*out=[1-9]\d* spray=[1-9]"]),
    "repair": (600, "--pilot-demo --pilot-salvo --pilot-melt --pilot-tour --pilot-exterior",
        [r"SALVO .* cell=",r"restored=True shield=60.0",r"\[Armor\] .*stamp=0 missing=0"]),
    "split": (322, "--pilot-demo --pilot-break --pilot-exterior",
        [r"\[Break\] .*chunks=[1-9]\d* detached=[1-9]\d* alive=[1-9]"]),
    "wreck": (425, "--pilot-demo --pilot-doom", [r"room=missile_magazine .*alive=False",
        r"detached=[1-9]",r"destroyed=True chunks=[1-9]"]),
    "fleet": (176, "--fleet-trial=100 --maneuvers --tactics-only", ["initial=100",
        r"side=0 .*Left = [1-9].*Right = [1-9].*Engaged = True", r"side=1 .*Engaged = True"]),
    "market": (85, "--services-demo=6 --prices-demo --trade-trial",
        [r"\[TradeDesk\] good=\w+ qty=1 .*quotes=[1-9]\d* routes=[1-9]\d* refused=False"]),
    # [Battle] belongs to the visible combat overlay. Headless runs verify the
    # late shield impact through the range scenario's simulation telemetry.
    "last_hit": (224, "--pilot-demo --pilot-range --pilot-exterior --armory=mixed --battery=bow",
        [r"\[Field\] hit tick=273 .*shield=17\.7\d"]),
    "fleet_pass": (227, "--fleet-trial=50 --fleet-pass --clean", ["initial=50", r"\[FleetResult\] count=50"]),
    "receiver": (174, "--echo-trial --echo-scan", [r"\[EchoTrial\] E_4_0 docked=False"]),
    "tune": (62, "--echo-trial", [r"\[EchoTrial\] E_TUNE docked=False"]),
    "return": (62, "--echo-trial --echo-home", [r"\[EchoTrial\] E_HOME docked=True"]),
    "law": (85, "--services-demo=7 --prices-demo --wanted", [r"\[Diplomacy\] .*refused=True"]),
}


def check(name, log, profile):
    errors = re.findall(r"^.*(?:ERROR:|Exception|ObjectDB|ok=False|FAILED|SCRIPT ERROR).*", log, re.M)
    frames, _, checks = CASES[name]
    # The workshop round trip frees Main and its audio director. Its terminal
    # state is the restored editor, whose lifetime is bounded by --quit-after.
    end = (r"STUDIO ready=True test=False\s+STUDIO returned" if name == "deck"
           else rf"\[Capture\] {frames} frames complete")
    for pattern in [r"\[SpaceNext\] A246\b", end, *checks]:
        if not re.search(pattern, log):
            errors.append("missing " + pattern)
    if name == "rejected" and list(profile.rglob("saves/auto.json")):
        errors.append("unexpected autosave")
    if name == "career" and not list(profile.rglob("saves/manual.json")):
        errors.append("missing manual save")
    if name == "deck" and len(set(re.findall(r"DECK (deck_\w+) ok=True", log))) != 12:
        errors.append("expected 12 different hulls")
    return errors


def run(name, args):
    frames, options, _ = CASES[name]
    with tempfile.TemporaryDirectory(prefix="uzay-" + name + "-") as tmp:
        env = os.environ.copy()
        for key in ("XDG_DATA_HOME", "XDG_CONFIG_HOME", "XDG_CACHE_HOME"):
            env[key] = str(Path(tmp) / key)
        argv = [args.engine, "--main-pack", str(args.pack), "--language", "tr", "--headless",
                "--fixed-fps", "24", "--quit-after", str(frames + 1), "--", "--autopilot",
                "--no-hdr", "--perf-log", f"--capture-frames={frames}", *options.split()]
        try:
            proc = subprocess.run(argv, cwd=args.pack.parent, env=env, timeout=150, text=True,
                                  encoding="utf8", errors="replace", stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        except (subprocess.TimeoutExpired, OSError) as exc:
            return name, [str(exc)]
        (args.output / (name + ".log")).write_text(proc.stdout, encoding="utf8")
        errors = check(name, proc.stdout, Path(tmp))
        if proc.returncode:
            errors.append(f"exit {proc.returncode}")
        return name, errors


def check_wing_movie(log):
    """A real rendering pass can play hit audio after the capture callback."""
    before, mark, after = log.partition("[Capture] 227 frames complete, draining playback")
    return (mark and "[SpaceNext] A246" in before
            and re.search(r"\[Wing\] action=4 .*affected=4", before)
            and re.search(r"\[Battle\] .*kind=Hit ", after)
            and "Done recording movie" in after
            and not re.search(r"ERROR:|Exception|ObjectDB|still in use at exit", log))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("engine", type=Path)
    parser.add_argument("pack", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--jobs", type=int, choices=range(1, 5), default=2)
    parser.add_argument("--case", action="append", choices=CASES)
    parser.add_argument("--wing-movie", type=Path, help="Also verify a 227-frame warband recording log.")
    parser.add_argument("--gameplay",action="store_true",help="Run functional checks without the timing pass")
    args = parser.parse_args()
    if not sys.platform.startswith("linux"):
        parser.error("Requires Linux XDG isolation for save tests")
    args.engine = args.engine.resolve(strict=True)
    args.pack = args.pack.resolve(strict=True)
    args.output.mkdir(parents=True, exist_ok=True)
    cases = args.case or [name for name in CASES if not args.gameplay or name!="fleet_pass"]
    failed = 0
    with concurrent.futures.ThreadPoolExecutor(max_workers=args.jobs) as pool:
        for name, errors in pool.map(lambda case: run(case, args), cases):
            failed += int(bool(errors))
            print("FAIL" if errors else "PASS", name, " | ".join(errors), flush=True)
    print(f"{len(cases)-failed}/{len(cases)} passed")
    if args.wing_movie:
        ok = check_wing_movie(args.wing_movie.read_text(encoding="utf-8-sig"))
        print("PASS" if ok else "FAIL", "wing_movie")
        failed += int(not ok)
    return int(bool(failed))


if __name__ == "__main__":
    sys.exit(main())
