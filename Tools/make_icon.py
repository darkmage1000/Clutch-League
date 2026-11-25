"""Clutch League app icon + crest (original art): a gold-trimmed shield with a lightning bolt (the clutch moment)
and three stars, on a dark arena gradient with two stage-light beams.
Writes Assets/Icons/icon_full.png, icon_background.png, icon_foreground.png (Android adaptive) and
Assets/Resources/UI/crest.png (transparent crest for the title screen and header).
Run from the project folder:  python Tools/make_icon.py"""
import math, os
from PIL import Image, ImageDraw, ImageFilter

S = 1024
GOLD = (255, 188, 51)
GOLD_DARK = (196, 128, 20)
NAVY = (14, 18, 34)
VIOLET = (52, 26, 92)

def background(size=S):
    img = Image.new("RGB", (size, size), NAVY)
    px = img.load()
    cx, cy = size * 0.5, size * 0.42
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - cx, y - cy) / (size * 0.75)
            t = max(0.0, min(1.0, 1.0 - d))
            px[x, y] = tuple(int(NAVY[i] + (VIOLET[i] - NAVY[i]) * t) for i in range(3))
    # two stage-light beams from the top corners
    beams = Image.new("L", (size, size), 0)
    bd = ImageDraw.Draw(beams)
    for sx in (0.08, 0.92):
        top = (size * sx, -size * 0.05)
        bd.polygon([top, (size * 0.5 + (sx - 0.5) * size * 0.25, size * 1.05), (size * 0.5 + (sx - 0.5) * size * 0.05, size * 1.05)], fill=70)
    beams = beams.filter(ImageFilter.GaussianBlur(size * 0.04))
    light = Image.new("RGB", (size, size), (120, 150, 255))
    img = Image.composite(light, img, beams.point(lambda v: int(v * 0.55)))
    # floor glow
    glow = Image.new("L", (size, size), 0)
    ImageDraw.Draw(glow).ellipse([size * 0.1, size * 0.78, size * 0.9, size * 1.12], fill=110)
    glow = glow.filter(ImageFilter.GaussianBlur(size * 0.06))
    img = Image.composite(Image.new("RGB", (size, size), (255, 170, 60)), img, glow.point(lambda v: int(v * 0.35)))
    return img

def shield_points(cx, cy, w, h):
    # heater shield: a top edge with a small dip, straight sides for the upper part, then curving in to the point
    top = cy - h * 0.46
    pts = [(cx - w * 0.5, top), (cx - w * 0.25, top - h * 0.03), (cx, top + h * 0.02), (cx + w * 0.25, top - h * 0.03), (cx + w * 0.5, top)]
    n = 30
    for i in range(1, n + 1):
        t = i / n                                   # 0 at the top corner, 1 at the point
        y = top + h * t
        x = cx + w * 0.5 * (1.0 if t < 0.38 else math.cos((t - 0.38) / 0.62 * math.pi / 2) ** 0.85)
        pts.append((x, y))
    for i in range(n - 1, -1, -1):
        t = i / n
        y = top + h * t
        x = cx - w * 0.5 * (1.0 if t < 0.38 else math.cos((t - 0.38) / 0.62 * math.pi / 2) ** 0.85)
        pts.append((x, y))
    return pts

def star(cx, cy, r):
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        rr = r if i % 2 == 0 else r * 0.45
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    return pts

def crest(size=S, scale=1.0):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, cy = size * 0.5, size * 0.53
    w, h = size * 0.64 * scale, size * 0.70 * scale
    # outer gold rim, then a darker inner field
    d.polygon(shield_points(cx, cy, w, h), fill=GOLD)
    d.polygon(shield_points(cx, cy + h * 0.01, w * 0.86, h * 0.9), fill=GOLD_DARK)
    d.polygon(shield_points(cx, cy + h * 0.015, w * 0.8, h * 0.85), fill=(26, 22, 52))
    # inner field gradient (lighter at the top)
    field = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    fd = ImageDraw.Draw(field)
    for i in range(40):
        t = i / 39
        col = (int(60 - 30 * t), int(44 - 22 * t), int(120 - 70 * t), 255)
        fd.polygon(shield_points(cx, cy + h * 0.02 + h * 0.4 * t * 0.0, w * 0.82 * (1 - t * 0.0), h * 0.82), fill=None)
    # lightning bolt
    b = w * 0.36
    bolt = [(cx + b * 0.18, cy - h * 0.30), (cx - b * 0.42, cy + h * 0.04), (cx - b * 0.02, cy + h * 0.04),
            (cx - b * 0.22, cy + h * 0.30), (cx + b * 0.46, cy - h * 0.08), (cx + b * 0.04, cy - h * 0.08)]
    shadow = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).polygon([(x + size * 0.012, y + size * 0.014) for x, y in bolt], fill=(0, 0, 0, 150))
    img = Image.alpha_composite(img, shadow.filter(ImageFilter.GaussianBlur(size * 0.008)))
    d = ImageDraw.Draw(img)
    d.polygon(bolt, fill=GOLD)
    d.polygon([bolt[0], bolt[1], bolt[2], bolt[5]], fill=(255, 214, 110))
    # three stars over the shield
    for k, dx in enumerate((-0.17, 0.0, 0.17)):
        r = size * (0.045 if k == 1 else 0.035) * scale
        d.polygon(star(cx + dx * size * scale, cy - h * 0.62 - (r * 0.25 if k == 1 else 0), r), fill=GOLD)
    return img

def main():
    os.makedirs("Assets/Icons", exist_ok=True)
    os.makedirs("Assets/Resources/UI", exist_ok=True)
    bg = background()
    bg.save("Assets/Icons/icon_background.png")
    full = bg.convert("RGBA")
    full = Image.alpha_composite(full, crest(S, 0.9))
    full.convert("RGB").save("Assets/Icons/icon_full.png")
    # adaptive foreground: launchers crop to a circle / squircle - keep the crest inside the middle two thirds
    crest(S, 0.62).save("Assets/Icons/icon_foreground.png")
    # the crest alone for the game's own screens
    crest(512, 0.95).save("Assets/Resources/UI/crest.png")
    print("ok")

if __name__ == "__main__":
    main()
