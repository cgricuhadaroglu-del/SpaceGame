#!/usr/bin/env python3
"""Tam Uzay Windows x64 dışa aktarımını ZIP köküne paketler ve içeriğini doğrular."""
import argparse
import hashlib
import os
from pathlib import Path
from tempfile import NamedTemporaryFile
from zipfile import ZIP_DEFLATED, ZipFile

DATA = "data_Uzay_windows_x86_64/"
REQUIRED = {"Uzay.exe", "Uzay.pck"} | {
    DATA + name for name in (
        "GodotSharp.dll", "Uzay.dll", "Uzay.Sim.dll", "Uzay.deps.json",
        "Uzay.runtimeconfig.json", "coreclr.dll",
    )
}


def check_export(files):
    missing = sorted(name for name in REQUIRED if name not in files or not files[name].stat().st_size)
    if missing:
        raise ValueError("Eksik veya boş oyun dosyası " + ", ".join(missing))
    with files["Uzay.exe"].open("rb") as exe:
        header = exe.read(64)
        if len(header) != 64 or header[:2] != b"MZ":
            raise ValueError("Geçersiz Uzay.exe")
        exe.seek(int.from_bytes(header[60:64], "little"))
        if exe.read(6) != b"PE\0\0\x64\x86":
            raise ValueError("Uzay.exe Windows x64 biçiminde olmalı")
    with files["Uzay.pck"].open("rb") as pck:
        if pck.read(4) != b"GDPC":
            raise ValueError("Geçersiz Uzay.pck")


def digest(stream):
    result = hashlib.sha256()
    for chunk in iter(lambda: stream.read(1024 * 1024), b""):
        result.update(chunk)
    return result.digest()


def package(root, output):
    root, output = root.resolve(), output.resolve()
    if not root.is_dir() or output.suffix.lower() != ".zip" or root in output.parents:
        raise ValueError("Oyun klasörü ile klasörün dışında bir ZIP yolu belirtin")
    files = {}
    seen = set()
    for file in sorted(root.rglob("*")):
        key = file.relative_to(root).as_posix()
        if file.is_symlink() or root not in file.resolve().parents:
            raise ValueError("Bağlantı paketlenemez " + key)
        if file.name in (".git", ".godot", ".env", "override.cfg") or file.suffix.lower() == ".zip":
            raise ValueError("Temiz dışa aktarım klasörü seçin. Bulunan öğe " + key)
        if not file.is_file():
            continue
        if key.casefold() in seen or "\\" in key or ":" in key:
            raise ValueError("Windows dosya adı çakışması " + key)
        seen.add(key.casefold())
        files[key] = file
    check_export(files)
    output.parent.mkdir(parents=True, exist_ok=True)
    with NamedTemporaryFile(dir=output.parent, suffix=".tmp", delete=False) as stream:
        part = Path(stream.name)
    try:
        with ZipFile(part, "w", compression=ZIP_DEFLATED, compresslevel=5) as arc:
            for name, file in files.items():
                arc.write(file, name)
        with ZipFile(part) as arc:
            if set(arc.namelist()) != set(files) or len(arc.namelist()) != len(files):
                raise ValueError("ZIP içeriği kaynak diziniyle uyuşmadı")
            for name, file in files.items():
                with file.open("rb") as source, arc.open(name) as copy:
                    if digest(source) != digest(copy):
                        raise ValueError("Dosya özeti uyuşmadı " + name)
        with part.open("rb") as data:
            sha = digest(data).hex()
        os.replace(part, output)
        print(f"{output.name} • {len(files)} dosya • Windows x64 • SHA-256 {sha}")
    finally:
        part.unlink(missing_ok=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("oyun", type=Path)
    parser.add_argument("zip", type=Path)
    args = parser.parse_args()
    try:
        package(args.oyun, args.zip)
    except (ValueError, OSError) as error:
        parser.error(str(error))
