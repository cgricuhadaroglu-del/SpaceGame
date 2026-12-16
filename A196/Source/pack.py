"""Replace the graphical payload of the standalone Uzay Godot 4.7 PCK.

    python Source/pack.py ../six/live/Uzay.pck art live/Uzay.pck

All PNGs and frames.json are packed as raw files for Godot FileAccess.
Optional logo.png and icon.png replace the boot image and application icon.
No engine import step or third-party Python modules are needed.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import struct
import tempfile

U32 = struct.Struct("<I")
ENTRY = struct.Struct("<QQ16sI")
UID = struct.Struct("<QI")
PNG = b"\x89PNG\r\n\x1a\n"


def require(ok, message):
    if not ok:
        raise ValueError(message)


def take(f, size):
    data = f.read(size)
    require(len(data) == size, "Truncated PCK or metadata")
    return data


def blob(data):
    return U32.pack(len(data)) + data


def get_blob(f):
    return take(f, U32.unpack(take(f, 4))[0])


def index(f):
    size = f.seek(0, 2)
    f.seek(0)
    header = take(f, 40)
    magic, version, major, _, _, flags, base, table = struct.unpack("<4sIIIIIQQ", header)
    require((magic, version, major, flags) == (b"GDPC", 4, 4, 2),
            "Expected an unencrypted, standalone Godot 4 v4 pack with relative offsets")
    require(40 <= base <= table <= size - 4, "Invalid PCK directory")
    header += take(f, base - 40)
    f.seek(table)
    result = {}
    for _ in range(U32.unpack(take(f, 4))[0]):
        path = get_blob(f).rstrip(b"\0").decode("utf-8")
        require(path and path not in result and "\0" not in path, "Invalid entry " + path)
        offset, length, checksum, flags = ENTRY.unpack(take(f, ENTRY.size))
        require(base + offset + length <= table, "Out-of-bounds entry " + path)
        result[path] = (base + offset, length, checksum, flags)
    require(f.tell() == size, "Unexpected trailing data in standalone pack")
    return header, result


def payload(f, name, entry):
    offset, length, checksum, _ = entry
    f.seek(offset)
    data = take(f, length)
    require(hashlib.md5(data).digest() == checksum, "PCK checksum mismatch for " + name)
    return data


def removed(path):
    key = path.removeprefix("res://").casefold()
    return (key.startswith(("assets/sprites", "art196/")) or
            key.endswith((".ctex", ".png", ".jpg", ".jpeg", ".webp", ".ico", ".svg")))


def clean_uids(data):
    from io import BytesIO
    f = BytesIO(data)
    records = []
    for _ in range(U32.unpack(take(f, 4))[0]):
        record = take(f, UID.size)
        _, length = UID.unpack(record)
        path = take(f, length)
        if not removed(path.decode("utf-8")):
            records.append(record + path)
    require(not f.read(1), "Unexpected trailing UID metadata")
    return U32.pack(len(records)) + b"".join(records)


def project(data, art):
    from io import BytesIO
    f = BytesIO(data)
    require(take(f, 4) == b"ECFG", "Invalid project.binary")
    settings = {}
    for _ in range(U32.unpack(take(f, 4))[0]):
        key = get_blob(f)
        settings[key] = get_blob(f)
    require(not f.read(1), "Unexpected trailing project metadata")
    for key, image in ((b"application/boot_splash/image", "art196/logo.png"),
                       (b"application/config/icon", "art196/icon.png")):
        settings.pop(key, None)
        if image in art:
            raw = ("res://" + image).encode("utf-8")
            # Godot's encoded String variant has type 4 and four-byte padding.
            settings[key] = U32.pack(4) + blob(raw) + bytes(-len(raw) % 4)
    # With no replacement, display only the configured boot background.
    settings[b"application/boot_splash/show_image"] = struct.pack(
        "<II", 1, int("art196/logo.png" in art))
    return (b"ECFG" + U32.pack(len(settings)) +
            b"".join(blob(k) + blob(v) for k, v in settings.items()))


def collect(folder):
    files = {"art196/frames.json": folder / "frames.json"}
    for path in sorted(folder.rglob("*.png")):
        rel = path.relative_to(folder).as_posix()
        require("\\" not in rel and ".." not in PurePosixPath(rel).parts, "Invalid art path")
        files["art196/" + rel] = path
    require(len(files) > 1, "No PNG art found")
    require(len({name.casefold() for name in files}) == len(files), "Duplicate art paths")
    for name, file in files.items():
        require(file.is_file() and not file.is_symlink() and folder.resolve() in file.resolve().parents,
                "Invalid or missing art file " + str(file))
    return files


def pack(source, folder, target):
    require(source.resolve() != target.resolve(), "Output must differ from input")
    assets = collect(folder)
    target.parent.mkdir(parents=True, exist_ok=True)
    temporary = None
    try:
        with source.open("rb") as original, tempfile.NamedTemporaryFile(
                dir=target.parent, suffix=".pck.tmp", delete=False) as out:
            temporary = Path(out.name)
            header, old = index(original)
            require({"project.binary", ".godot/uid_cache.bin"} <= old.keys(),
                    "Missing project or UID metadata")
            names = sorted({n for n in old if not removed(n)} | set(assets))
            out.write(header)
            records = {}
            # Verify removed entries too, so a damaged input is never silently accepted.
            for name, entry in old.items():
                if removed(name):
                    payload(original, name, entry)
            for name in names:
                if name in assets:
                    data = assets[name].read_bytes()
                    if name.endswith(".png"):
                        require(data.startswith(PNG) and data.endswith(b"IEND\xaeB\x60\x82"),
                                "Invalid or incomplete PNG " + name)
                    else:
                        require(isinstance(json.loads(data), (dict, list)), "Invalid frame index")
                    flags = 0
                else:
                    data = payload(original, name, old[name])
                    flags = old[name][3]
                    if name == "project.binary":
                        data = project(data, assets)
                    elif name == ".godot/uid_cache.bin":
                        data = clean_uids(data)
                    if name.endswith((".scn", ".tscn", ".bin", ".binary", ".remap")):
                        require(b"res://assets/sprites" not in data and b".ctex" not in data,
                                "Legacy resource reference in " + name)
                records[name] = (out.tell(), len(data), hashlib.md5(data).digest(), flags)
                out.write(data)
                out.write(bytes(-out.tell() % 16))
            table = out.tell()
            out.write(U32.pack(len(records)))
            for name, (pos, length, digest, flags) in records.items():
                path = name.encode("utf-8")
                out.write(blob(path + bytes(-len(path) % 4)))
                out.write(ENTRY.pack(pos - len(header), length, digest, flags))
            out.seek(32)
            out.write(struct.pack("<Q", table))
        with temporary.open("rb") as result:
            checked, entries = index(result)
            require(checked == header[:32] + struct.pack("<Q", table) + header[40:],
                    "PCK header mismatch")
            require(list(entries) == names and entries == records, "PCK index mismatch")
            for name, entry in entries.items():
                payload(result, name, entry)
        os.replace(temporary, target)
        print(f"{target.name} verified, {len(entries)} entries, "
              f"{len(assets)-1} raw PNGs and frames.json, {len(old)-len(names)+len(assets)} removed")
    finally:
        if temporary:
            temporary.unlink(missing_ok=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("folder", type=Path)
    parser.add_argument("target", type=Path)
    args = parser.parse_args()
    try:
        pack(args.source, args.folder, args.target)
    except (OSError, ValueError, struct.error) as error:
        parser.error(str(error))
