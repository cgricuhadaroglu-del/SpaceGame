"""Check four full-resolution, fixed-camera FleetTrial logs and report real elapsed FPS."""

from pathlib import Path
import argparse
import csv
import math
import re
import statistics
import sys


def read_run(path, count):
    text = path.read_text(encoding="utf-8-sig")
    # Count a shutdown diagnostic separately, only after a complete sample.
    before, marker, after = text.partition("[FleetResult]")
    exit_pattern = r"(?m)^ERROR: (\d+) resources? still in use at exit"
    exit_resources = sum(int(x) for x in re.findall(exit_pattern, after))
    checked = before + marker + re.sub(exit_pattern, "", after)
    if any(word in checked for word in ("ERROR:", "Exception:", "SHADER ERROR")):
        raise ValueError(f"{path}: error in engine log")
    results = [line for line in text.splitlines() if "[FleetResult]" in line]
    if len(results) != 1 or f"[FleetStart] initial={count} " not in text:
        raise ValueError(f"{path}: missing or repeated trial")
    data = dict(re.findall(r"(\w+)=(\S+)", results[0]))
    times = [int(x) / 1000 for x in data.pop("frame_us").split(",")]
    row = {k: int(v) for k, v in data.items()}
    if (row['width'], row['height'], row['count']) != (1920, 1080, count):
        raise ValueError(f"{path}: unexpected resolution or ship count")
    if len(times) != 96 or min(times) <= 0 or row['projectiles'] < 1:
        raise ValueError(f"{path}: no combat or invalid timing samples")
    return dict(ships=count, remaining=row['remaining'], peak_projectiles=row['projectiles'],
                fps=round(1000 / statistics.mean(times), 3),
                p95_ms=round(sorted(times)[math.ceil(len(times) * .95) - 1], 2),
                allocated_kib_per_frame=round(row['bytes'] / (1024 * len(times)), 1),
                gen0=row['gen0'], exit_resources=exit_resources, final_rss_mib=round(row['rss'] / 1048576, 1),
                nodes_start=row["nodes0"], nodes_end=row["nodes1"], cache_peak_logged=max([0] + [
                    int(x) for x in re.findall(r"\[HullCache\] active=(\d+)", text)]))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("prefix", help="Path before -10.log, -25.log, -50.log, -100.log")
    args = parser.parse_args()
    rows = [read_run(Path(f"{args.prefix}-{n}.log"), n) for n in (10, 25, 50, 100)]
    writer = csv.DictWriter(sys.stdout, rows[0].keys())
    writer.writeheader()
    writer.writerows(rows)
