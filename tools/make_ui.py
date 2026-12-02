"""Generates the UI skin (9-slice frames) and icons for Crossroads Tavern.

Writes PNGs into Assets/Tavern/Resources/UI. Run: python3 tools/make_ui.py
Every frame is drawn at 4x and downsampled for smooth edges.
"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Tavern", "Resources", "UI")
SS = 4


def hexc(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def rrect_mask(w, h, r):
    m = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, w - 1, h - 1], radius=r, fill=255)
    return m


def vgrad(w, h, top, bot, mid=None):
    img = Image.new("RGBA", (w, h))
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / max(1, h - 1)
        if mid is not None:
            c = lerp(top, mid, t * 2) if t < 0.5 else lerp(mid, bot, (t - 0.5) * 2)
        else:
            c = lerp(top, bot, t)
        d.line([(0, y), (w, y)], fill=c)
    return img


def frame(name, size, radius, top, bot, border=None, bw=0, inner=None, iw=0, highlight=0, shadow=0, mid=None, grain=0, rivets=False, size_h=None):
    """A rounded 9-slice frame: gradient fill, outer border, inner line, top highlight."""
    W = size * SS
    H = (size_h or size) * SS
    R = radius * SS
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    body = vgrad(W, H, top, bot, mid)
    if grain:
        # subtle horizontal wood/leather grain
        g = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        gd = ImageDraw.Draw(g)
        import random
        rnd = random.Random(len(name))
        for _ in range(grain):
            y = rnd.randint(0, H)
            gd.line([(0, y), (W, y + rnd.randint(-6, 6))], fill=(0, 0, 0, rnd.randint(8, 22)), width=rnd.randint(1, 3) * SS // 2)
        body = Image.alpha_composite(body, g)
    img.paste(body, (0, 0), rrect_mask(W, H, R))
    d = ImageDraw.Draw(img)
    if highlight:
        hl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(hl).rounded_rectangle([bw * SS + SS, bw * SS + SS, W - bw * SS - SS, H * 0.5], radius=max(1, R - bw * SS), fill=(255, 255, 255, highlight))
        hl = hl.filter(ImageFilter.GaussianBlur(3 * SS))
        m = rrect_mask(W, H, R)
        img = Image.composite(Image.alpha_composite(img, hl), img, m)
        d = ImageDraw.Draw(img)
    if shadow:
        sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(sh).rectangle([0, H - 6 * SS, W, H], fill=(0, 0, 0, shadow))
        sh = sh.filter(ImageFilter.GaussianBlur(2 * SS))
        img = Image.composite(Image.alpha_composite(img, sh), img, rrect_mask(W, H, R))
        d = ImageDraw.Draw(img)
    if border:
        d.rounded_rectangle([SS // 2, SS // 2, W - SS // 2 - 1, H - SS // 2 - 1], radius=R, outline=border, width=bw * SS)
    if inner:
        o = (bw + 1) * SS
        d.rounded_rectangle([o, o, W - o - 1, H - o - 1], radius=max(1, R - o), outline=inner, width=iw * SS)
    if rivets:
        for (x, y) in ((R * 0.62, R * 0.62), (W - R * 0.62, R * 0.62), (R * 0.62, H - R * 0.62), (W - R * 0.62, H - R * 0.62)):
            r = 3 * SS
            d.ellipse([x - r, y - r, x + r, y + r], fill=hexc("#E8C46A"), outline=hexc("#6B4410"), width=SS)
    out = img.resize((W // SS, H // SS), Image.LANCZOS)
    out.save(os.path.join(OUT, name + ".png"))


# ------------------------------------------------------------------ icons
def icon(name, draw_fn, size=96):
    W = size * SS
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    draw_fn(d, W, img)
    # soft drop shadow
    alpha = img.split()[3]
    sh = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    sh.putalpha(alpha.point(lambda a: int(a * 0.45)))
    sh = sh.filter(ImageFilter.GaussianBlur(3 * SS))
    base = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    base.paste(sh, (SS * 2, SS * 3), sh)
    base = Image.alpha_composite(base, img)
    base.resize((size, size), Image.LANCZOS).save(os.path.join(OUT, "i_" + name + ".png"))


def P(W, *pts):
    return [(x * W, y * W) for x, y in pts]


def coin(d, W, img):
    d.ellipse(P(W, (0.1, 0.1), (0.9, 0.9)), fill=hexc("#B8761C"))
    d.ellipse(P(W, (0.1, 0.06), (0.9, 0.86)), fill=hexc("#F2C14E"), outline=hexc("#8A5410"), width=W // 40)
    d.ellipse(P(W, (0.22, 0.18), (0.78, 0.74)), outline=hexc("#C88A22"), width=W // 30)
    d.polygon(P(W, (0.5, 0.25), (0.6, 0.45), (0.5, 0.65), (0.4, 0.45)), fill=hexc("#FFF0B0"))


def bowl(d, W, img):
    for i, x in enumerate((0.38, 0.5, 0.62)):
        d.arc(P(W, (x - 0.06, 0.08), (x + 0.06, 0.38)), 200, 340, fill=(255, 255, 255, 170), width=W // 40)
    d.chord(P(W, (0.1, 0.25), (0.9, 0.95)), 0, 180, fill=hexc("#C8A27A"), outline=hexc("#5A3A22"), width=W // 40)
    d.ellipse(P(W, (0.1, 0.45), (0.9, 0.65)), fill=hexc("#B5552F"), outline=hexc("#5A3A22"), width=W // 50)
    d.ellipse(P(W, (0.3, 0.48), (0.42, 0.56)), fill=hexc("#E8A04A"))
    d.ellipse(P(W, (0.55, 0.5), (0.66, 0.58)), fill=hexc("#7E9B4A"))


def helmet(d, W, img, col="#B8BEC6"):
    d.pieslice(P(W, (0.18, 0.12), (0.82, 0.86)), 180, 360, fill=hexc(col), outline=hexc("#3A3D42"), width=W // 40)
    d.rectangle(P(W, (0.18, 0.48), (0.82, 0.78)), fill=hexc(col), outline=hexc("#3A3D42"), width=W // 40)
    d.rectangle(P(W, (0.46, 0.14), (0.54, 0.62)), fill=hexc("#8C9199"))
    d.rectangle(P(W, (0.24, 0.5), (0.44, 0.58)), fill=hexc("#2B2B33"))
    d.rectangle(P(W, (0.56, 0.5), (0.76, 0.58)), fill=hexc("#2B2B33"))
    d.polygon(P(W, (0.5, 0.02), (0.62, 0.14), (0.38, 0.14)), fill=hexc("#C8483A"))


def cog(d, W, img):
    cx, cy = 0.5 * W, 0.5 * W
    pts = []
    for i in range(16):
        a = i * math.pi / 8
        r = 0.42 * W if i % 2 == 0 else 0.32 * W
        for da in (-0.12, 0.12):
            pts.append((cx + math.cos(a + da) * r, cy + math.sin(a + da) * r))
    d.polygon(pts, fill=hexc("#9AA0A8"), outline=hexc("#3A3D42"))
    d.ellipse(P(W, (0.33, 0.33), (0.67, 0.67)), fill=hexc("#5A5F66"))
    d.ellipse(P(W, (0.42, 0.42), (0.58, 0.58)), fill=(0, 0, 0, 0))


def star(d, W, img, col="#FFD36B"):
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        r = 0.45 if i % 2 == 0 else 0.19
        pts.append((W * (0.5 + math.cos(a) * r), W * (0.54 + math.sin(a) * r)))
    d.polygon(pts, fill=hexc(col), outline=hexc("#8A5A10"))


def scroll(d, W, img):
    d.rectangle(P(W, (0.2, 0.18), (0.8, 0.82)), fill=hexc("#EAD9B5"), outline=hexc("#6B4423"), width=W // 40)
    for y in (0.16, 0.8):
        d.rounded_rectangle(P(W, (0.12, y - 0.04), (0.88, y + 0.08)), radius=W // 25, fill=hexc("#A9773F"), outline=hexc("#5A3A22"), width=W // 50)
    for i in range(4):
        y = 0.32 + i * 0.11
        d.line(P(W, (0.3, y), (0.7 - (i % 2) * 0.1, y)), fill=hexc("#8A6038"), width=W // 40)
    d.ellipse(P(W, (0.56, 0.6), (0.72, 0.76)), fill=hexc("#C8483A"))


def swordshield(d, W, img):
    d.polygon(P(W, (0.66, 0.06), (0.74, 0.14), (0.34, 0.62), (0.26, 0.54)), fill=hexc("#D8DDE3"), outline=hexc("#5A5F66"))
    d.line(P(W, (0.2, 0.46), (0.42, 0.7)), fill=hexc("#B8862F"), width=W // 14)
    d.line(P(W, (0.3, 0.6), (0.16, 0.76)), fill=hexc("#6B4423"), width=W // 14)
    d.pieslice(P(W, (0.42, 0.24), (0.94, 0.98)), 0, 180, fill=hexc("#8E3B2E"), outline=hexc("#3A1A12"), width=W // 40)
    d.rectangle(P(W, (0.42, 0.3), (0.94, 0.61)), fill=hexc("#8E3B2E"), outline=hexc("#3A1A12"), width=W // 40)
    d.rectangle(P(W, (0.45, 0.33), (0.91, 0.6)), fill=hexc("#8E3B2E"))
    d.ellipse(P(W, (0.6, 0.48), (0.76, 0.64)), fill=hexc("#D9B35A"))


def house(d, W, img):
    d.polygon(P(W, (0.5, 0.06), (0.95, 0.46), (0.05, 0.46)), fill=hexc("#B5432F"), outline=hexc("#4A1A12"))
    d.rectangle(P(W, (0.16, 0.44), (0.84, 0.92)), fill=hexc("#E9DCC0"), outline=hexc("#5A3A22"), width=W // 40)
    d.rectangle(P(W, (0.42, 0.62), (0.58, 0.92)), fill=hexc("#6B4423"))
    d.rectangle(P(W, (0.22, 0.54), (0.36, 0.68)), fill=hexc("#FFC36B"), outline=hexc("#5A3A22"), width=W // 60)
    d.rectangle(P(W, (0.64, 0.54), (0.78, 0.68)), fill=hexc("#FFC36B"), outline=hexc("#5A3A22"), width=W // 60)
    d.rectangle(P(W, (0.7, 0.1), (0.8, 0.3)), fill=hexc("#8D8A84"))


def book(d, W, img):
    d.rounded_rectangle(P(W, (0.18, 0.1), (0.82, 0.9)), radius=W // 20, fill=hexc("#5B3A8E"), outline=hexc("#2A1A40"), width=W // 40)
    d.rectangle(P(W, (0.18, 0.1), (0.3, 0.9)), fill=hexc("#3E2766"))
    star_small = [(0.56, 0.32), (0.6, 0.44), (0.72, 0.46), (0.62, 0.53), (0.66, 0.66), (0.56, 0.58), (0.46, 0.66), (0.5, 0.53), (0.4, 0.46), (0.52, 0.44)]
    d.polygon(P(W, *star_small), fill=hexc("#FFD36B"))


def clock(d, W, img):
    d.ellipse(P(W, (0.08, 0.08), (0.92, 0.92)), fill=hexc("#F1E6C8"), outline=hexc("#5A3A22"), width=W // 20)
    d.line(P(W, (0.5, 0.5), (0.5, 0.22)), fill=hexc("#3A2A1E"), width=W // 18)
    d.line(P(W, (0.5, 0.5), (0.7, 0.6)), fill=hexc("#3A2A1E"), width=W // 18)


def sword(d, W, img):
    d.polygon(P(W, (0.78, 0.06), (0.94, 0.06), (0.94, 0.22), (0.4, 0.72), (0.28, 0.6)), fill=hexc("#E2E6EC"), outline=hexc("#5A5F66"))
    d.line(P(W, (0.18, 0.5), (0.5, 0.82)), fill=hexc("#D9B35A"), width=W // 10)
    d.line(P(W, (0.34, 0.66), (0.12, 0.88)), fill=hexc("#6B4423"), width=W // 10)
    d.ellipse(P(W, (0.04, 0.82), (0.18, 0.96)), fill=hexc("#D9B35A"))


def bow(d, W, img):
    d.arc(P(W, (0.1, 0.06), (0.9, 0.94)), 120, 240, fill=hexc("#8A5A2B"), width=W // 10)
    d.line(P(W, (0.3, 0.12), (0.3, 0.88)), fill=hexc("#EEEEEE"), width=W // 50)
    d.line(P(W, (0.3, 0.5), (0.95, 0.5)), fill=hexc("#6B4423"), width=W // 30)
    d.polygon(P(W, (0.95, 0.5), (0.82, 0.42), (0.82, 0.58)), fill=hexc("#B8BEC6"))
    d.polygon(P(W, (0.36, 0.5), (0.26, 0.4), (0.26, 0.6)), fill=hexc("#C8483A"))


def staff(d, W, img):
    d.line(P(W, (0.3, 0.95), (0.62, 0.3)), fill=hexc("#7A5232"), width=W // 12)
    d.ellipse(P(W, (0.52, 0.04), (0.88, 0.4)), fill=hexc("#7FE3FF"), outline=hexc("#2A6B8A"), width=W // 40)
    d.ellipse(P(W, (0.6, 0.1), (0.72, 0.22)), fill=(255, 255, 255, 220))


def chest(d, W, img):
    d.rectangle(P(W, (0.1, 0.42), (0.9, 0.9)), fill=hexc("#8A5A33"), outline=hexc("#3A2210"), width=W // 40)
    d.pieslice(P(W, (0.1, 0.16), (0.9, 0.68)), 180, 360, fill=hexc("#A9773F"), outline=hexc("#3A2210"), width=W // 40)
    d.rectangle(P(W, (0.1, 0.4), (0.9, 0.48)), fill=hexc("#D9B35A"))
    d.rectangle(P(W, (0.44, 0.42), (0.56, 0.6)), fill=hexc("#D9B35A"), outline=hexc("#6B4410"))


def lock(d, W, img):
    d.arc(P(W, (0.26, 0.08), (0.74, 0.6)), 180, 360, fill=hexc("#9AA0A8"), width=W // 10)
    d.rounded_rectangle(P(W, (0.18, 0.4), (0.82, 0.92)), radius=W // 16, fill=hexc("#D9B35A"), outline=hexc("#6B4410"), width=W // 40)
    d.ellipse(P(W, (0.44, 0.56), (0.56, 0.68)), fill=hexc("#3A2210"))


def check(d, W, img):
    d.ellipse(P(W, (0.06, 0.06), (0.94, 0.94)), fill=hexc("#4E8F3A"), outline=hexc("#1E3A14"), width=W // 30)
    d.line(P(W, (0.26, 0.52), (0.44, 0.7), (0.76, 0.32)), fill=(255, 255, 255, 255), width=W // 9, joint="curve")


def skull(d, W, img):
    d.ellipse(P(W, (0.16, 0.08), (0.84, 0.72)), fill=hexc("#EDE6D6"), outline=hexc("#3A2A1E"), width=W // 40)
    d.rectangle(P(W, (0.32, 0.6), (0.68, 0.88)), fill=hexc("#EDE6D6"), outline=hexc("#3A2A1E"), width=W // 40)
    d.ellipse(P(W, (0.26, 0.34), (0.46, 0.54)), fill=hexc("#3A2A1E"))
    d.ellipse(P(W, (0.54, 0.34), (0.74, 0.54)), fill=hexc("#3A2A1E"))
    for x in (0.42, 0.5, 0.58):
        d.line(P(W, (x, 0.74), (x, 0.88)), fill=hexc("#3A2A1E"), width=W // 50)


def trophy(d, W, img):
    d.chord(P(W, (0.2, 0.0), (0.8, 0.66)), 0, 180, fill=hexc("#F2C14E"), outline=hexc("#8A5410"), width=W // 40)
    d.rectangle(P(W, (0.2, 0.1), (0.8, 0.34)), fill=hexc("#F2C14E"), outline=hexc("#8A5410"), width=W // 40)
    d.rectangle(P(W, (0.22, 0.12), (0.78, 0.36)), fill=hexc("#F2C14E"))
    d.arc(P(W, (0.04, 0.12), (0.3, 0.44)), 90, 270, fill=hexc("#C88A22"), width=W // 22)
    d.arc(P(W, (0.7, 0.12), (0.96, 0.44)), 270, 90, fill=hexc("#C88A22"), width=W // 22)
    d.rectangle(P(W, (0.44, 0.6), (0.56, 0.78)), fill=hexc("#C88A22"))
    d.rounded_rectangle(P(W, (0.28, 0.78), (0.72, 0.92)), radius=W // 30, fill=hexc("#6B4423"))


def bell(d, W, img):
    d.chord(P(W, (0.18, 0.1), (0.82, 0.9)), 180, 360, fill=hexc("#F2C14E"), outline=hexc("#8A5410"), width=W // 40)
    d.polygon(P(W, (0.18, 0.5), (0.82, 0.5), (0.92, 0.78), (0.08, 0.78)), fill=hexc("#F2C14E"), outline=hexc("#8A5410"))
    d.ellipse(P(W, (0.42, 0.74), (0.58, 0.92)), fill=hexc("#8A5410"))


def heart(d, W, img):
    d.ellipse(P(W, (0.1, 0.16), (0.52, 0.58)), fill=hexc("#D9475A"))
    d.ellipse(P(W, (0.48, 0.16), (0.9, 0.58)), fill=hexc("#D9475A"))
    d.polygon(P(W, (0.12, 0.44), (0.88, 0.44), (0.5, 0.9)), fill=hexc("#D9475A"))
    d.ellipse(P(W, (0.22, 0.24), (0.36, 0.36)), fill=(255, 255, 255, 140))


def bolt(d, W, img):
    d.polygon(P(W, (0.56, 0.04), (0.2, 0.56), (0.46, 0.56), (0.38, 0.96), (0.8, 0.4), (0.52, 0.4), (0.66, 0.04)), fill=hexc("#FFD36B"), outline=hexc("#8A5410"))


def mace(d, W, img):
    # cleric: a mace with a golden sun head
    d.line(P(W, (0.2, 0.92), (0.58, 0.42)), fill=hexc("#7A5232"), width=W // 11)
    d.line(P(W, (0.14, 0.86), (0.3, 0.98)), fill=hexc("#D9B35A"), width=W // 14)
    for k in range(8):
        import math
        a = k * math.pi / 4
        cx, cy = 0.66, 0.32
        d.polygon(P(W, (cx + math.cos(a) * 0.3, cy + math.sin(a) * 0.3), (cx + math.cos(a + 0.35) * 0.16, cy + math.sin(a + 0.35) * 0.16), (cx + math.cos(a - 0.35) * 0.16, cy + math.sin(a - 0.35) * 0.16)), fill=hexc("#F2C14E"), outline=hexc("#8A5410"))
    d.ellipse(P(W, (0.5, 0.16), (0.82, 0.48)), fill=hexc("#FFE7A0"), outline=hexc("#8A5410"), width=W // 40)
    d.ellipse(P(W, (0.58, 0.22), (0.68, 0.32)), fill=(255, 255, 255, 220))


def dagger(d, W, img):
    # rogue: two crossed daggers
    for flip in (False, True):
        def F(x, y):
            return (1 - x, y) if flip else (x, y)
        d.polygon(P(W, F(0.86, 0.06), F(0.92, 0.12), F(0.44, 0.62), F(0.36, 0.56)), fill=hexc("#D8DDE6"), outline=hexc("#4A4F58"))
        d.line(P(W, F(0.26, 0.5), F(0.5, 0.74)), fill=hexc("#6B4A8E"), width=W // 14)
        d.line(P(W, F(0.38, 0.62), F(0.14, 0.86)), fill=hexc("#3A2A1E"), width=W // 12)
        d.ellipse(P(W, F(0.06, 0.84), F(0.18, 0.96)) if not flip else P(W, (0.82, 0.84), (0.94, 0.96)), fill=hexc("#D9B35A"))


def wagon(d, W, img):
    d.chord(P(W, (0.12, 0.1), (0.88, 0.7)), 180, 360, fill=hexc("#EDE3C8"), outline=hexc("#6B5A3E"), width=W // 40)
    d.rectangle(P(W, (0.08, 0.4), (0.92, 0.64)), fill=hexc("#8A5A33"), outline=hexc("#3A2210"), width=W // 40)
    for x in (0.26, 0.74):
        d.ellipse(P(W, (x - 0.15, 0.56), (x + 0.15, 0.86)), fill=hexc("#5A3A22"), outline=hexc("#2A1A10"), width=W // 40)
        d.ellipse(P(W, (x - 0.04, 0.67), (x + 0.04, 0.75)), fill=hexc("#D9B35A"))


def claw(d, W, img):
    # bestiary: a book with three claw marks
    d.rounded_rectangle(P(W, (0.14, 0.08), (0.86, 0.92)), radius=W // 20, fill=hexc("#5A3A22"), outline=hexc("#2A1A10"), width=W // 40)
    d.rectangle(P(W, (0.2, 0.14), (0.8, 0.86)), fill=hexc("#7A2E2E"))
    for k in range(3):
        x = 0.34 + k * 0.14
        d.line(P(W, (x, 0.24), (x + 0.1, 0.76)), fill=hexc("#F2E6C8"), width=W // 18)


def rings(d, W, img):
    d.ellipse(P(W, (0.08, 0.3), (0.58, 0.8)), outline=hexc("#F2C14E"), width=W // 11)
    d.ellipse(P(W, (0.42, 0.3), (0.92, 0.8)), outline=hexc("#E0E4EA"), width=W // 11)
    d.polygon(P(W, (0.33, 0.14), (0.4, 0.28), (0.26, 0.28)), fill=hexc("#8FD8FF"), outline=hexc("#2A6B8A"))


def dummy(d, W, img):
    # training dummy: a straw target on a post
    d.line(P(W, (0.5, 0.3), (0.5, 0.96)), fill=hexc("#7A5232"), width=W // 10)
    d.line(P(W, (0.2, 0.5), (0.8, 0.5)), fill=hexc("#7A5232"), width=W // 12)
    d.ellipse(P(W, (0.3, 0.04), (0.7, 0.44)), fill=hexc("#D9B95A"), outline=hexc("#6B5A2E"), width=W // 40)
    d.ellipse(P(W, (0.4, 0.14), (0.6, 0.34)), fill=hexc("#C8483A"))
    d.ellipse(P(W, (0.46, 0.2), (0.54, 0.28)), fill=hexc("#F2E6C8"))


def gift(d, W, img):
    d.rectangle(P(W, (0.14, 0.4), (0.86, 0.92)), fill=hexc("#C8483A"), outline=hexc("#6A1E16"), width=W // 40)
    d.rectangle(P(W, (0.08, 0.28), (0.92, 0.44)), fill=hexc("#E0574A"), outline=hexc("#6A1E16"), width=W // 40)
    d.rectangle(P(W, (0.44, 0.28), (0.56, 0.92)), fill=hexc("#FFD36B"))
    d.ellipse(P(W, (0.22, 0.06), (0.5, 0.3)), outline=hexc("#FFD36B"), width=W // 14)
    d.ellipse(P(W, (0.5, 0.06), (0.78, 0.3)), outline=hexc("#FFD36B"), width=W // 14)


def main():
    os.makedirs(OUT, exist_ok=True)
    # frames (9-slice: border set in code)
    frame("panel", 96, 22, hexc("#3A2416"), hexc("#20130A"), border=hexc("#C99A45"), bw=3, inner=hexc("#5A3A1C", 200), iw=1, highlight=18, grain=60, rivets=True)
    frame("card", 64, 14, hexc("#5A3B24"), hexc("#3F2817"), border=hexc("#1E120A", 220), bw=2, inner=hexc("#7A5534", 140), iw=1, highlight=16, grain=30)
    frame("card_hi", 64, 14, hexc("#56653A"), hexc("#34401F"), border=hexc("#9FE08A"), bw=2, inner=hexc("#7FA05A", 140), iw=1, highlight=18)
    frame("parch", 64, 12, hexc("#F3E6C6"), hexc("#DCC69A"), border=hexc("#8A6038"), bw=2, highlight=30, grain=20)
    frame("btn", 64, 16, hexc("#F7C25A"), hexc("#C07818"), border=hexc("#5A3510"), bw=2, inner=hexc("#FFE6A0", 160), iw=1, highlight=60, shadow=60, mid=hexc("#E39C34"))
    frame("btn_down", 64, 16, hexc("#C07818"), hexc("#E39C34"), border=hexc("#5A3510"), bw=2, highlight=10)
    frame("btn_green", 64, 16, hexc("#7DC35A"), hexc("#3E7A28"), border=hexc("#1E3A14"), bw=2, inner=hexc("#B6F09A", 140), iw=1, highlight=50, shadow=60, mid=hexc("#5CA040"))
    frame("btn_red", 64, 16, hexc("#E0705A"), hexc("#9A3424"), border=hexc("#3A120A"), bw=2, inner=hexc("#FFB0A0", 140), iw=1, highlight=50, shadow=60)
    frame("btn_off", 64, 16, hexc("#6E6258"), hexc("#4A4038"), border=hexc("#241E1A"), bw=2, inner=hexc("#8A7E74", 120), iw=1, highlight=20, shadow=40)
    frame("btn_dark", 64, 16, hexc("#3E2A1A"), hexc("#28190E"), border=hexc("#120A05"), bw=2, inner=hexc("#5A4028", 160), iw=1, highlight=14)
    frame("tab_on", 64, 14, hexc("#F7C25A"), hexc("#C98626"), border=hexc("#5A3510"), bw=2, highlight=50)
    frame("tab_off", 64, 14, hexc("#2E1F14"), hexc("#22160D"), border=hexc("#6B4A28"), bw=2)
    frame("bar", 48, 23, hexc("#ffffff"), hexc("#d8d8d8"), highlight=80, size_h=48)
    frame("bar_bg", 48, 23, hexc("#120A05", 200), hexc("#2A1A0E", 200), border=hexc("#000000", 120), bw=1, size_h=48)
    frame("tag", 64, 26, hexc("#24160C", 225), hexc("#120A05", 225), border=hexc("#C99A45", 200), bw=2)
    frame("tag_hi", 64, 26, hexc("#FFD970"), hexc("#E0A23A"), border=hexc("#6B4410"), bw=2, highlight=60)
    frame("pill", 64, 26, hexc("#120A05", 170), hexc("#24160C", 170), border=hexc("#C99A45", 120), bw=1)
    frame("topbar", 96, 4, hexc("#3E2A1A"), hexc("#1E130A"), grain=80)
    frame("navbar", 96, 4, hexc("#2A1B10"), hexc("#160D06"), grain=40)
    frame("toast", 64, 18, hexc("#2E1F14", 240), hexc("#1E130A", 240), border=hexc("#C99A45"), bw=2, highlight=12)
    frame("round", 64, 31, hexc("#ffffff"), hexc("#ffffff"))
    frame("glow", 64, 31, hexc("#ffffff", 0), hexc("#ffffff", 0))
    # soft radial glow for highlights
    W = 128
    g = Image.new("RGBA", (W, W), (255, 255, 255, 0))
    for r in range(W // 2, 0, -1):
        a = int(255 * (1 - r / (W / 2)) ** 2)
        ImageDraw.Draw(g).ellipse([W / 2 - r, W / 2 - r, W / 2 + r, W / 2 + r], fill=(255, 255, 255, a))
    g.save(os.path.join(OUT, "glow.png"))
    # ornament divider
    D = Image.new("RGBA", (512 * 2, 32 * 2), (0, 0, 0, 0))
    dd = ImageDraw.Draw(D)
    dd.line([(20, 32), (1004, 32)], fill=hexc("#C99A45"), width=3)
    dd.polygon([(512, 14), (530, 32), (512, 50), (494, 32)], fill=hexc("#E8C46A"), outline=hexc("#6B4410"))
    for x in (470, 554):
        dd.ellipse([x - 6, 26, x + 6, 38], fill=hexc("#C99A45"))
    D.resize((512, 32), Image.LANCZOS).save(os.path.join(OUT, "divider.png"))

    for n, f in (("coin", coin), ("meal", bowl), ("hero", helmet), ("scrap", cog), ("star", star), ("quest", scroll), ("gear", swordshield),
                 ("tavern", house), ("more", book), ("clock", clock), ("warrior", sword), ("ranger", bow), ("mage", staff), ("chest", chest),
                 ("lock", lock), ("check", check), ("skull", skull), ("trophy", trophy), ("bell", bell), ("heart", heart), ("bolt", bolt),
                 ("cleric", mace), ("rogue", dagger), ("wagon", wagon), ("beast", claw), ("rings", rings), ("dummy", dummy), ("gift", gift)):
        icon(n, f)
    print("UI written to", os.path.abspath(OUT))


if __name__ == "__main__":
    main()
