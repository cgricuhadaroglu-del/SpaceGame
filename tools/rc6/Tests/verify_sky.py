"""Usage: python verify_sky.py Uzay.pck Source/Hooks/Sky.cs (Pillow with WebP support)."""
import hashlib
import io
from pathlib import Path
import re
import struct
import sys
from PIL import Image


def stars(archive):
    with open(archive, "rb") as f:
        header = f.read(40)
        assert header[:8] == b"GDPC\x04\0\0\0"
        base, directory = struct.unpack_from("<QQ", header, 24)
        f.seek(directory)
        data = f.read()
        count, = struct.unpack_from("<I", data, 0)
        pos = 4
        for _ in range(count):
            length, = struct.unpack_from("<I", data, pos)
            pos += 4
            path = data[pos:pos+length].rstrip(b"\0").decode()
            pos += length
            off, size, digest, _flags = struct.unpack_from("<QQ16sI", data, pos)
            pos += 36
            matched = re.fullmatch(r"\.godot/imported/bg_stars_([012])\.webp-[a-f0-9]+\.ctex", path)
            if not matched:
                continue
            f.seek(base+off)
            payload = f.read(size)
            assert hashlib.md5(payload).digest() == digest
            assert payload[56:60] == b"RIFF" and payload[64:72] == b"WEBPVP8L"
            with Image.open(io.BytesIO(payload[56:])) as image:
                assert image.size == (2048, 2048)
                yield int(matched[1]), digest.hex(), image.convert("RGB")


def verify(archive, cs):
    text = Path(cs).read_text(encoding="utf8")
    seen = set()
    for layer, md5, rgb in stars(archive):
        assert md5 in text and layer not in seen
        seen.add(layer)
        if layer == 0:
            lo_x, hi_x, lo_y, hi_y = map(float, re.findall(r"far_px\.[xy] [<>]= ([\d.]+)", text))
            x0, y0, x1, y1 = rgb.getbbox()
            assert lo_x <= x0-4 and lo_y <= y0-4 and hi_x >= x1+4 and hi_y >= y1+4
            print(f"{layer}: RGB footprint {rgb.getbbox()}, padded box verified")
            continue
        name = ("", "middle_rows", "near_rows")[layer]
        bits = re.search(name + r"\[16\] = \{([\d, ]+)\}", text)[1]
        rows = list(map(int, bits.split(",")))
        assert len(rows) == 16
        empty = 0
        for y in range(16):
            for x in range(16):
                rect = (x*128-4, y*128-4, (x+1)*128+4, (y+1)*128+4)
                occupied = rgb.crop(rect).getbbox() is not None
                assert bool(rows[y] & (1 << x)) == occupied, (layer, x, y)
                empty += int(not occupied)
        print(f"{layer}: {empty}/256 guarded tiles have zero RGB")
    assert seen == {0, 1, 2}


if __name__ == "__main__":
    verify(*sys.argv[1:])
