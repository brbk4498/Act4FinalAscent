"""Add raw, lossless artwork to a Godot 4.5 PCK v3 at build time."""
import hashlib
from pathlib import Path
import struct
import sys


def pack(base: Path, assets: Path, output: Path) -> None:
    data = bytearray(base.read_bytes())
    if data[:4] != b"GDPC" or struct.unpack_from("<I", data, 4)[0] != 3:
        raise ValueError("Expected a Godot PCK v3")
    file_base, directory = struct.unpack_from("<QQ", data, 24)
    count = struct.unpack_from("<I", data, directory)[0]
    cursor = directory + 4
    names = set()
    for _ in range(count):
        length = struct.unpack_from("<I", data, cursor)[0]
        cursor += 4
        names.add(bytes(data[cursor:cursor + length]).rstrip(b"\0").decode())
        cursor += length + 36
    entries = bytearray(data[directory + 4:cursor])
    added = 0
    checks = {}
    for path in sorted(assets.rglob("*")):
        if not path.is_file():
            continue
        if path.suffix.lower() not in {".png", ".webp", ".json"}:
            raise ValueError(f"Unexpected asset: {path}")
        name = "Act4FinalAscent/assets/" + path.relative_to(assets).as_posix()
        if name in names:
            raise ValueError(f"Duplicate PCK entry: {name}")
        names.add(name)
        payload = path.read_bytes()
        data.extend(b"\0" * (-len(data) % 32))
        offset = len(data) - file_base
        data.extend(payload)
        encoded = name.encode()
        encoded += b"\0" * (-len(encoded) % 4)
        entries.extend(struct.pack("<I", len(encoded)) + encoded)
        entries.extend(struct.pack("<QQ", offset, len(payload)))
        entries.extend(hashlib.md5(payload).digest())
        entries.extend(struct.pack("<I", 0))
        checks[name] = (offset, len(payload), hashlib.sha256(payload).digest())
        added += 1
    data.extend(b"\0" * (-len(data) % 32))
    struct.pack_into("<Q", data, 32, len(data))
    data.extend(struct.pack("<I", count + added))
    data.extend(entries)
    output.write_bytes(data)
    # Verify the directory and the bytes as the engine will read them.
    packed = output.read_bytes()
    table = struct.unpack_from("<Q", packed, 32)[0]
    cursor = table + 4
    for _ in range(count + added):
        length = struct.unpack_from("<I", packed, cursor)[0]
        cursor += 4
        name = packed[cursor:cursor + length].rstrip(b"\0").decode()
        cursor += length
        offset, size = struct.unpack_from("<QQ", packed, cursor)
        cursor += 36
        if name in checks:
            expected_offset, expected_size, digest = checks.pop(name)
            if (offset != expected_offset or size != expected_size or
                    hashlib.sha256(packed[file_base + offset:file_base + offset + size]).digest() != digest):
                raise ValueError(f"Packed asset verification failed: {name}")
    if checks:
        raise ValueError("Missing packed assets")
    print(f"Packed {added} artwork files")


if __name__ == "__main__":
    base, assets, output = (Path(arg) for arg in sys.argv[1:4])
    if "--remove-staged" in sys.argv:
        assets = assets.resolve(strict=True)
        if (assets.name != "assets" or assets.parent.name != "Act4FinalAscent"
                or not assets.parent.parent.name.startswith("package-")
                or assets.parent.parent.parent.name != "artifacts"):
            raise ValueError("Only generated package assets can be removed")
    pack(base, assets, output)
    if "--remove-staged" in sys.argv:
        for path in sorted(assets.rglob("*"), reverse=True):
            if path.is_file():
                path.unlink()
            else:
                path.rmdir()
        assets.rmdir()
