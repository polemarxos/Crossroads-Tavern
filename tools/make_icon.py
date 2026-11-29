"""Generates the Golem Forge app icon: a low-poly stone golem head with a glowing ember rune.

Writes Assets/GolemForge/Icon/icon.png (full icon), icon_bg.png and icon_fg.png
(Android adaptive icon layers). Run: python3 tools/make_icon.py
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

S = 1024
SS = 3
W = S * SS
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "GolemForge", "Icon")


def hexc(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def shade(c, k):
    return tuple(max(0, min(255, int(v * k))) for v in c[:3]) + (c[3],)


def background():
    img = Image.new("RGBA", (W, W))
    d = ImageDraw.Draw(img)
    top, bot = hexc("#3A2A44"), hexc("#140F16")
    for y in range(W):
        t = y / W
        d.line([(0, y), (W, y)], fill=tuple(int(top[i] * (1 - t) + bot[i] * t) for i in range(3)) + (255,))
    # forge glow from below
    glow = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse([W * 0.1, W * 0.55, W * 0.9, W * 1.25], fill=hexc("#FF6A2B", 150))
    img = Image.alpha_composite(img, glow.filter(ImageFilter.GaussianBlur(W * 0.12)))
    rnd = random.Random(9)
    step = W // 7
    pts = {}
    for gy in range(-1, 9):
        for gx in range(-1, 9):
            pts[(gx, gy)] = (gx * step + rnd.randint(-step // 3, step // 3), gy * step + rnd.randint(-step // 3, step // 3))
    layer = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    for gy in range(-1, 8):
        for gx in range(-1, 8):
            a, b, c, e = pts[(gx, gy)], pts[(gx + 1, gy)], pts[(gx + 1, gy + 1)], pts[(gx, gy + 1)]
            for tri in ((a, b, c), (a, c, e)):
                k = rnd.uniform(-1, 1)
                ld.polygon(tri, fill=(255, 255, 255, int(12 * k)) if k > 0 else (0, 0, 0, int(-30 * k)))
    img = Image.alpha_composite(img, layer)
    # embers
    d = ImageDraw.Draw(img)
    for i in range(26):
        x, y = rnd.uniform(0.08, 0.92) * W, rnd.uniform(0.45, 0.95) * W
        r = rnd.uniform(0.004, 0.011) * W
        d.ellipse([x - r, y - r, x + r, y + r], fill=hexc("#FFB74D", rnd.randint(120, 230)))
    return img


def facet_poly(d, pts, col, light_dir=(-0.6, -0.8)):
    cx = sum(p[0] for p in pts) / len(pts)
    cy = sum(p[1] for p in pts) / len(pts)
    n = len(pts)
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]
        mx, my = (a[0] + b[0]) / 2 - cx, (a[1] + b[1]) / 2 - cy
        ln = math.hypot(mx, my) or 1
        light = (mx * light_dir[0] + my * light_dir[1]) / ln
        d.polygon([(cx, cy), a, b], fill=shade(col, 1.0 + 0.25 * light))


def golem_layer():
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    sh = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([W * 0.2, W * 0.78, W * 0.8, W * 0.9], fill=(0, 0, 0, 120))
    img = Image.alpha_composite(img, sh.filter(ImageFilter.GaussianBlur(W * 0.02)))
    d = ImageDraw.Draw(img)
    stone, dark = hexc("#B9A88E"), hexc("#7A6C58")
    # shoulders
    facet_poly(d, [(W * 0.12, W * 0.86), (W * 0.16, W * 0.66), (W * 0.32, W * 0.6), (W * 0.36, W * 0.84)], dark)
    facet_poly(d, [(W * 0.88, W * 0.86), (W * 0.84, W * 0.66), (W * 0.68, W * 0.6), (W * 0.64, W * 0.84)], dark)
    # head: chunky octagon block
    head = [(W * 0.30, W * 0.30), (W * 0.42, W * 0.20), (W * 0.58, W * 0.20), (W * 0.70, W * 0.30),
            (W * 0.72, W * 0.62), (W * 0.62, W * 0.80), (W * 0.38, W * 0.80), (W * 0.28, W * 0.62)]
    facet_poly(d, head, stone)
    # brow
    d.polygon([(W * 0.30, W * 0.40), (W * 0.70, W * 0.40), (W * 0.66, W * 0.46), (W * 0.34, W * 0.46)], fill=shade(stone, 0.7))
    # cracks
    d.line([(W * 0.44, W * 0.22), (W * 0.47, W * 0.30), (W * 0.44, W * 0.36)], fill=shade(stone, 0.55), width=int(W * 0.008))
    d.line([(W * 0.66, W * 0.56), (W * 0.61, W * 0.62)], fill=shade(stone, 0.55), width=int(W * 0.008))
    # glowing eyes
    eyes = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    ed = ImageDraw.Draw(eyes)
    for ex in (0.405, 0.595):
        ed.polygon([(W * (ex - 0.06), W * 0.49), (W * (ex + 0.06), W * 0.49), (W * (ex + 0.045), W * 0.535), (W * (ex - 0.045), W * 0.535)], fill=hexc("#FFE27A"))
    glow = eyes.filter(ImageFilter.GaussianBlur(W * 0.025))
    img = Image.alpha_composite(img, glow)
    img = Image.alpha_composite(img, eyes)
    d = ImageDraw.Draw(img)
    # mouth slot
    d.polygon([(W * 0.42, W * 0.66), (W * 0.58, W * 0.66), (W * 0.56, W * 0.69), (W * 0.44, W * 0.69)], fill=shade(stone, 0.5))
    # ember rune on the forehead
    rune = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rune)
    cx, cy, r = W * 0.5, W * 0.31, W * 0.06
    rd.polygon([(cx, cy - r * 1.3), (cx + r, cy), (cx, cy + r * 1.1), (cx - r, cy)], fill=hexc("#FF6A2B"))
    img = Image.alpha_composite(img, rune.filter(ImageFilter.GaussianBlur(W * 0.03)))
    img = Image.alpha_composite(img, rune)
    d = ImageDraw.Draw(img)
    d.polygon([(cx, cy - r * 0.8), (cx + r * 0.45, cy), (cx, cy + r * 0.6), (cx - r * 0.45, cy)], fill=hexc("#FFD180"))
    return img


def main():
    os.makedirs(OUT, exist_ok=True)
    bg = background()
    fg = golem_layer()
    full = Image.alpha_composite(bg, fg)
    # rounded-square mask for the legacy icon
    mask = Image.new("L", (W, W), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, W - 1, W - 1], radius=int(W * 0.2), fill=255)
    icon = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    icon.paste(full, (0, 0), mask)
    icon.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon.png"))
    bg.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon_bg.png"))
    # adaptive foreground: keep the golem inside the 66% safe zone
    small = fg.resize((int(W * 0.72), int(W * 0.72)), Image.LANCZOS)
    fgl = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    fgl.paste(small, (int(W * 0.14), int(W * 0.15)), small)
    fgl.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon_fg.png"))
    print("icons written to", os.path.abspath(OUT))


if __name__ == "__main__":
    main()
