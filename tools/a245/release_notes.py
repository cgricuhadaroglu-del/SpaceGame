"""Update the release notes in a copy of the Windows PCK."""
import hashlib
import json
from pathlib import Path
import struct
from tempfile import TemporaryDirectory


if __package__:
    from .Source import pack
else:
    from Source import pack

NOTES = "data/changelog.json"


def update_notes(pck_path, notes_path, core_ship=None, *, economy_dir=None):
    """Verify the input and all new entries before atomically replacing the copy."""
    target = Path(pck_path)
    notes = Path(notes_path).read_bytes()
    log = json.loads(notes.decode("utf-8"))
    replacements = {NOTES: notes}
    if core_ship is not None:
        layout = Path(core_ship).read_bytes()
        pack.require(json.loads(layout)["id"] == "orgu_cekirdek", "Unexpected ship blueprint")
        replacements["data/ships/orgu_cekirdek.json"] = layout
    if economy_dir is not None:
        for filename, field in (("economy.json", "goods"), ("galaxy.json", "generatorVersion")):
            raw = (Path(economy_dir) / filename).read_bytes()
            data = json.loads(raw.decode("utf-8-sig"))
            pack.require(isinstance(data,dict) and field in data, "Invalid economy data " + filename)
            replacements["data/" + filename] = raw
    pack.require(isinstance(log, dict) and isinstance(log.get("entries"), list)
                 and log["entries"], "Missing changelog entries")
    pack.require(not target.is_symlink(), "Expected a copied PCK")
    with TemporaryDirectory(dir=target.parent) as work:
        temp = Path(work) / target.name
        with target.open("rb") as source, temp.open("wb") as out:
            header, old = pack.index(source)
            for name in replacements:
                pack.require(name in old and old[name][3] == 0, "Expected plain " + name)
            out.write(header)
            records = {}
            for name, entry in old.items():
                # A linked package reads all object art from the adjacent Grid.
                # Do not ship embedded raster frames from the input template.
                if name.startswith("art196/"):
                    continue
                data = pack.payload(source, name, entry)
                data = replacements.get(name, data)
                records[name] = (out.tell(), len(data), hashlib.md5(data).digest(), entry[3])
                out.write(data)
                out.write(bytes(-out.tell() % 16))

            table = struct.pack("<Q", out.tell())
            out.write(pack.U32.pack(len(records)))
            for name, (pos, length, digest, flags) in records.items():
                path = name.encode("utf-8")
                out.write(pack.blob(path + bytes(-len(path) % 4)))
                out.write(pack.ENTRY.pack(pos - len(header), length, digest, flags))
            out.seek(32)
            out.write(table)

        with temp.open("rb") as result:
            checked, entries = pack.index(result)
            pack.require(checked == header[:32] + table + header[40:], "PCK header mismatch")
            pack.require(entries == records, "PCK directory mismatch")
            for name, entry in entries.items():
                data = pack.payload(result, name, entry)
                if name in replacements:
                    pack.require(data == replacements[name], "Data mismatch in " + name)
                else:
                    pack.require(entry[1:] == old[name][1:], "Unexpected change in " + name)
        temp.replace(target)
