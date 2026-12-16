"""Validate the A196 Windows release or rebuild its art from the A196 checkout."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
from tempfile import TemporaryDirectory
from zipfile import ZipFile

from Source import pack

HERE = Path(__file__).resolve().parent
DATA = "data_Uzay_windows_x86_64"
ORIGINAL = "a5c123441c523382cac951bfd33ae15bef2570ca084292df3574b9869c0d1ad7"
PCK = "c662cc4818a06b7621806d46a87fe10797160b04c871ba75088fd2dc18128f77"
SHEETS = dict(ships=24, portraits=36, icons=36, planets=12, sky=1,
              crew=16, fx=16, glow=16, jets=16, parts=16, rocks=16, rooms=16, world=16)


def sha(path):
    with path.open("rb") as stream:
        h = hashlib.sha256()
        for block in iter(lambda: stream.read(1048576), b""):
            h.update(block)
        return h.hexdigest()


def check(ok, message):
    if not ok:
        raise ValueError(message)


def verify_pack(path):
    expected = {"art196/sky.png", "art196/frames.json"}
    for family, count in SHEETS.items():
        if family != "sky":
            expected.update(f"art196/{family}/{i:02d}.png" for i in range(count))
    with path.open("rb") as f:
        _, files = pack.index(f)
        check({p for p in files if pack.removed(p)} == expected, "Unexpected graphics in package")
        check(len(files) == 723, "PCK entry count")
        for name, item in files.items():
            data = pack.payload(f, name, item)
            if name == "art196/frames.json":
                frames = json.loads(data)
                check({k:len(v) for k, v in frames.items()} == SHEETS, "Frame counts")
                for group, entries in frames.items():
                    for i, entry in enumerate(entries):
                        file = "sky.png" if group == "sky" else f"{group}/{i:02d}.png"
                        check(entry["index"] == i and entry["file"] == file, file)
            if name.endswith(".png"):
                check(data.startswith(pack.PNG) and data.endswith(b"IEND\xaeB\x60\x82"), name)


def verify_zip(path, work):
    check(sha(path) == ORIGINAL, "Use the original SpaceGame-A196-RC7-Win64.zip")
    with ZipFile(path) as z:
        names = [v.filename for v in z.infolist() if not v.is_dir()]
        check(len(set(names)) == len(names) == 197, "ZIP entry count")
        check(z.testzip() is None, "CRC mismatch")
        # Only the pinned archive may be extracted.
        z.extractall(work)
    for n in ("Uzay.dll", "SpaceNext.dll", "GodotSharp.dll", "Uzay.Sim.dll", "coreclr.dll"):
        check((work / DATA / n).is_file(), n)
    with (work / "Uzay.exe").open("rb") as exe:
        header = exe.read(64)
        check(header[:2] == b"MZ", "EXE header")
        exe.seek(int.from_bytes(header[60:64], "little"))
        check(exe.read(6) == b"PE\x00\x00\x64\x86", "PE x64")
    check(sha(work / "Uzay.pck") == PCK, "Unexpected pack digest")
    verify_pack(work / "Uzay.pck")
    print("A196 RC7 Win64 OK. 197 files, 723 PCK entries, 237 PNGs.")


def hooks(src, game):
    ref = src / "ref"
    ref.mkdir(exist_ok=True)
    for n in ("Uzay.dll", "GodotSharp.dll", "Uzay.Sim.dll"):
        shutil.copy2(game / DATA / n, ref / n)
    subprocess.run(["dotnet", "build", "Hooks", "-c", "Release", "-p:Deterministic=true",
                    "-p:UseSharedCompilation=false", "-p:PathMap=" + str(src) + "=/src"],
                   cwd=src, check=True)
    shutil.copy2(src / "Hooks/bin/Release/net8.0/SpaceNext.dll", game / DATA / "SpaceNext.dll")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("output", type=Path, nargs="?")
    parser.add_argument("--compile-hooks", action="store_true", help="Build SpaceNext with .NET 8")
    parser.add_argument("--check-sources", action="store_true", help="Check unmodified release sources")
    args = parser.parse_args()
    if args.compile_hooks and args.output is None:
        parser.error("--compile-hooks needs an output path")
    if args.output is not None:
        check(not args.output.exists() and args.output.suffix.lower() == ".zip", "Choose an unused ZIP path")
    if args.check_sources:
        for name, expected in json.loads((HERE / "manifest.json").read_text(encoding="utf-8")).items():
            check(sha(HERE / name) == expected, "Source mismatch " + name)
    with TemporaryDirectory(prefix="uzay196-") as tmp:
        root = Path(tmp)
        game = root / "release"
        verify_zip(args.archive, game)
        if args.output is None:
            return
        stage = root / "src"
        src = stage / "Source"
        shutil.copytree(HERE / "Source", src,
                        ignore=shutil.ignore_patterns("ref", "bin", "obj", "__pycache__"))
        shutil.copytree(HERE / "art", stage / "art")
        subprocess.run([sys.executable, str(src / "slice_atlases.py")], cwd=stage, check=True)
        output_pack = root / "Uzay.pck"
        pack.pack(game / "Uzay.pck", stage / "assets196", output_pack)
        verify_pack(output_pack)
        if args.check_sources:
            check(sha(output_pack) == PCK, "Pack mismatch. Check PNG encoder versions")
        output_pack.replace(game / "Uzay.pck")
        if args.compile_hooks:
            hooks(src, game)
        subprocess.run([sys.executable, str(HERE.parent / "tools/win64-paket.py"),
                        str(game), str(args.output.resolve())], check=True)


if __name__ == "__main__":
    main()
