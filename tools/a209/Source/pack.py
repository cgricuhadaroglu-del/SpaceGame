"""Read and verify standalone Godot 4 v4 packages with relative offsets."""
import hashlib
import struct

U32 = struct.Struct("<I")
ENTRY = struct.Struct("<QQ16sI")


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
