"""Generates the Crossroads Tavern app icon: a hanging tavern sign with a foaming tankard at dusk.

Writes Assets/Tavern/Icon/icon.png (full icon), icon_bg.png and icon_fg.png
(Android adaptive icon layers). Run: python3 tools/make_icon.py
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

S = 1024
SS = 3
W = S * SS
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Tavern", "Icon")


def hexc(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def lerp(a, b, t):
    return tuple(int(a[i] * (1 - t) + b[i] * t) for i in range(4))


def background():
    img = Image.new("RGBA", (W, W))
    d = ImageDraw.Draw(img)
    top, mid, low = hexc("#2B2350"), hexc("#7A3E5E"), hexc("#E8946B")
    for y in range(W):
        t = y / W
        c = lerp(top, mid, t / 0.6) if t < 0.6 else lerp(mid, low, (t - 0.6) / 0.4)
        d.line([(0, y), (W, y)], fill=c)
    rnd = random.Random(4)
    for _ in range(45):
        x, y, r = rnd.randint(0, W), rnd.randint(0, int(W * 0.45)), rnd.randint(2, 5) * SS // 2
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 240, 210, rnd.randint(90, 200)))
    # rolling low-poly hills
    hills = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    hd = ImageDraw.Draw(hills)
    pts = [(0, W)]
    for i in range(9):
        pts.append((i * W / 8, W * (0.8 + 0.05 * math.sin(i * 1.7))))
    pts.append((W, W))
    hd.polygon(pts, fill=hexc("#2F4A35"))
    pts2 = [(0, W)] + [(i * W / 6, W * (0.88 + 0.04 * math.cos(i * 2.1))) for i in range(7)] + [(W, W)]
    hd.polygon(pts2, fill=hexc("#22382A"))
    img = Image.alpha_composite(img, hills)
    return img


def sign_layer():
    layer = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    iron = hexc("#1E1A18")
    # bracket arm from the left with a curl
    d.rectangle([W * 0.06, W * 0.17, W * 0.86, W * 0.2], fill=iron)
    d.rectangle([W * 0.06, W * 0.12, W * 0.1, W * 0.42], fill=iron)
    d.line([(W * 0.1, W * 0.36), (W * 0.32, W * 0.2)], fill=iron, width=int(W * 0.022))
    # chains
    for cx in (W * 0.25, W * 0.75):
        for k in range(4):
            y = W * 0.2 + k * W * 0.03
            d.ellipse([cx - W * 0.012, y, cx + W * 0.012, y + W * 0.035], outline=iron, width=int(W * 0.007))
    # wooden board with a rim
    bx0, by0, bx1, by1 = W * 0.16, W * 0.31, W * 0.84, W * 0.86
    shadow = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle([bx0 + W * 0.02, by0 + W * 0.03, bx1 + W * 0.02, by1 + W * 0.03], radius=int(W * 0.05), fill=(0, 0, 0, 120))
    shadow = shadow.filter(ImageFilter.GaussianBlur(10 * SS))
    layer = Image.alpha_composite(layer, shadow)
    d = ImageDraw.Draw(layer)
    d.rounded_rectangle([bx0, by0, bx1, by1], radius=int(W * 0.05), fill=hexc("#5A3A22"))
    d.rounded_rectangle([bx0 + W * 0.025, by0 + W * 0.025, bx1 - W * 0.025, by1 - W * 0.025], radius=int(W * 0.035), fill=hexc("#A9773F"))
    # plank lines
    for k in range(1, 5):
        y = by0 + (by1 - by0) * k / 5
        d.line([(bx0 + W * 0.03, y), (bx1 - W * 0.03, y)], fill=hexc("#8E6031"), width=int(W * 0.006))
    # tankard
    cx, cy = W * 0.48, W * 0.6
    mw, mh = W * 0.24, W * 0.27
    d.rounded_rectangle([cx + mw * 0.35, cy - mh * 0.25, cx + mw * 0.85, cy + mh * 0.3], radius=int(W * 0.05), outline=hexc("#6B4423"), width=int(W * 0.035))
    d.rounded_rectangle([cx - mw / 2, cy - mh / 2, cx + mw / 2, cy + mh / 2], radius=int(W * 0.025), fill=hexc("#E3A23A"))
    d.rectangle([cx + mw * 0.15, cy - mh / 2 + W * 0.01, cx + mw * 0.4, cy + mh / 2 - W * 0.01], fill=hexc("#F2C25C"))
    for y in (cy - mh * 0.28, cy + mh * 0.32):
        d.rectangle([cx - mw / 2 - W * 0.008, y, cx + mw / 2 + W * 0.008, y + W * 0.03], fill=hexc("#6B4423"))
    # foam
    foam = hexc("#FFF7E6")
    for i, (fx, fr) in enumerate(((-0.42, 0.075), (-0.15, 0.09), (0.15, 0.085), (0.4, 0.07))):
        x = cx + mw * fx
        y = cy - mh / 2 - W * 0.01
        r = W * fr * 0.75
        d.ellipse([x - r, y - r, x + r, y + r], fill=foam)
    d.ellipse([cx - mw * 0.45 - W * 0.02, cy - mh / 2 + W * 0.02, cx - mw * 0.45 + W * 0.04, cy - mh / 2 + W * 0.12], fill=foam)
    # sparkles
    for (sx, sy, sr) in ((0.3, 0.42, 0.018), (0.7, 0.45, 0.014), (0.68, 0.74, 0.012)):
        x, y, r = W * sx, W * sy, W * sr
        d.polygon([(x, y - r * 2), (x + r * 0.5, y - r * 0.5), (x + r * 2, y), (x + r * 0.5, y + r * 0.5), (x, y + r * 2), (x - r * 0.5, y + r * 0.5), (x - r * 2, y), (x - r * 0.5, y - r * 0.5)], fill=hexc("#FFF2B0"))
    return layer


def main():
    os.makedirs(OUT, exist_ok=True)
    bg = background()
    fg = sign_layer()
    full = Image.alpha_composite(bg, fg)
    mask = Image.new("L", (W, W), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, W - 1, W - 1], radius=int(W * 0.2), fill=255)
    icon = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    icon.paste(full, (0, 0), mask)
    icon.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon.png"))
    bg.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon_bg.png"))
    small = fg.resize((int(W * 0.7), int(W * 0.7)), Image.LANCZOS)
    fgc = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    off = (W - small.width) // 2
    fgc.paste(small, (off, off), small)
    fgc.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon_fg.png"))
    print("icons written to", os.path.abspath(OUT))


if __name__ == "__main__":
    main()
