"""Build-only compression of the staged boss sheets and arena art. No source edits."""
from io import BytesIO
from pathlib import Path
import sys

from PIL import Image, features


def compress(path: Path) -> int:
    original = path.stat().st_size
    with Image.open(path) as source:
        # Keep color profiles, DPI and source metadata verbatim in their PNG.
        if source.mode not in ("RGB", "RGBA") or source.info:
            print(f"Keep PNG with metadata: {path.name}", flush=True)
            return 0
        encoded = BytesIO()
        source.save(encoded, format="WEBP", lossless=True, exact=True, quality=82, method=4)
        if encoded.tell() >= original:
            return 0
        encoded.seek(0)
        with Image.open(encoded) as decoded:
            # A fully opaque RGBA sheet can decode as RGB. Compare all four
            # channels, including the RGB values behind transparent pixels.
            if decoded.mode == "RGB" and source.mode == "RGBA":
                decoded = decoded.convert("RGBA")
            if (decoded.size != source.size or decoded.mode != source.mode
                    or decoded.tobytes() != source.tobytes()):
                raise ValueError(f"Lossless round trip failed for {path}")

    target = path.with_suffix(".webp")
    target.write_bytes(encoded.getvalue())
    if target.read_bytes() != encoded.getvalue():
        raise IOError(f"Failed to verify {target}")
    path.unlink()
    return original - target.stat().st_size


def main(package: Path) -> None:
    package = package.resolve(strict=True)
    if (package.parent.parent.name != "artifacts" or not package.parent.name.startswith("package-")
            or not (package / (package.name + ".json")).is_file()):
        raise ValueError("Expected a staged release package under artifacts/package-VERSION")
    if not features.check("webp"):
        raise RuntimeError("Pillow needs lossless WebP support")
    for section in ("models", "arenas"):
        converted = saved = 0
        for path in sorted((package / "assets" / section).glob("*/*.png")):
            if not path.resolve().is_relative_to(package):
                raise ValueError(f"Outside staged package: {path}")
            delta = compress(path)
            if delta:
                saved += delta
                converted += 1
        print(f"{section}: {converted} verified lossless files, saved {saved:,} bytes", flush=True)


if __name__ == "__main__":
    main(Path(sys.argv[1]))
