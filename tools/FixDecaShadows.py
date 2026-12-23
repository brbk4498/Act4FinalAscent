"""Replace the hard baked shadow in each exported Deca frame with a soft one."""
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

folder = Path(__file__).resolve().parent.parent / "artifacts" / "deca"
meta = json.loads((folder / "clips.json").read_text())
width, height = meta["_width"], meta["_height"]
donu = Image.open(folder.parent / "donu" / "Idle.png").convert("RGBA").crop((0, 0, width, height))
reference = Image.new("L", (width, height))
reference_pixels = reference.load()
donu_pixels = donu.load()
for py in range(440, height):
    for px in range(width):
        r, g, b, alpha = donu_pixels[px, py]
        if alpha and max(r, g, b) <= 24 and max(r, g, b) - min(r, g, b) <= 2:
            reference_pixels[px, py] = int(alpha * .65)
reference_bounds = reference.getbbox()
if reference_bounds is None:
    raise RuntimeError("Donu's reference shadow was not found")
reference = reference.crop(reference_bounds)
reference_peak = max(reference.getdata())
for clip, count in meta.items():
    if clip.startswith("_"):
        continue
    path = folder / f"{clip}.png"
    sheet = Image.open(path).convert("RGBA")
    for index in range(count):
        x, y = (index % 8) * width, (index // 8) * height
        frame = sheet.crop((x, y, x + width, y + height))
        pixels = frame.load()
        shadow = []
        for py in range(440, height):
            for px in range(width):
                r, g, b, alpha = pixels[px, py]
                if alpha and max(r, g, b) <= 24 and max(r, g, b) - min(r, g, b) <= 2:
                    shadow.append((px, py))
                    pixels[px, py] = (0, 0, 0, 0)
        if shadow:
            left = min(p[0] for p in shadow)
            right = max(p[0] for p in shadow)
            top = min(p[1] for p in shadow)
            bottom = max(p[1] for p in shadow)
            overlay = Image.new("RGBA", (width, height))
            mask = Image.new("L", (right - left + 1, bottom - top + 1))
            ImageDraw.Draw(mask).ellipse((2, 3, mask.width - 3, mask.height - 4), fill=reference_peak)
            mask = mask.filter(ImageFilter.GaussianBlur(4))
            overlay.putalpha(Image.new("L", (width, height)))
            overlay.paste(Image.new("RGBA", mask.size, (0, 0, 0, 255)), (left, top), mask)
            frame = Image.alpha_composite(overlay, frame)
        sheet.paste(frame, (x, y))
    sheet.save(path, optimize=True)
    print(f"Updated {clip}: {count} frames")
