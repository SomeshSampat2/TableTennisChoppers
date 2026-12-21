"""Procedural PBR / billboard / logo texture generator for TableTennis High (PIL + numpy)."""
import os
import math
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Textures")
SPR = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Sprites")
FONTS = os.path.join(ROOT, "Assets", "TableTennisHigh", "Fonts")
os.makedirs(OUT, exist_ok=True)
os.makedirs(SPR, exist_ok=True)
random.seed(7); np.random.seed(7)

F_COND_XBI = "BarlowCondensed-ExtraBoldItalic.ttf"
F_COND_BI = "BarlowCondensed-BoldItalic.ttf"
F_COND_XB = "BarlowCondensed-ExtraBold.ttf"
F_COND_B = "BarlowCondensed-Bold.ttf"
F_COND_SB = "BarlowCondensed-SemiBold.ttf"
F_BARLOW_B = "Barlow-Bold.ttf"
F_BARLOW_SB = "Barlow-SemiBold.ttf"
F_BARLOW_M = "Barlow-Medium.ttf"
F_RAJ_B = "Rajdhani-Bold.ttf"
F_RAJ_SB = "Rajdhani-SemiBold.ttf"
F_CJK = "/System/Library/Fonts/Hiragino Sans GB.ttc"


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), size)


def save(img, name, folder=OUT):
    path = os.path.join(folder, name)
    img.save(path, "PNG", optimize=True)
    print("TEX", name, img.size, img.mode)


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def text_mask(text, fnt, pad=20, spacing=0):
    """Return L mask tightly sized with optional letter spacing."""
    if spacing == 0:
        bb = fnt.getbbox(text)
        w, h = bb[2] - bb[0] + pad * 2, bb[3] - bb[1] + pad * 2
        im = Image.new("L", (w, h), 0)
        d = ImageDraw.Draw(im)
        d.text((pad - bb[0], pad - bb[1]), text, font=fnt, fill=255)
        return im
    widths = []
    for ch in text:
        bb = fnt.getbbox(ch)
        widths.append(fnt.getlength(ch))
    asc, desc = fnt.getmetrics()
    w = int(sum(widths) + spacing * (len(text) - 1)) + pad * 2
    h = asc + desc + pad * 2
    im = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(im)
    x = pad
    for ch, cw in zip(text, widths):
        d.text((x, pad), ch, font=fnt, fill=255)
        x += cw + spacing
    return im


def draw_text_layer(text, fnt, fill, pad=24, spacing=0, stroke=0, stroke_fill=None):
    """RGBA text image, tight-cropped with padding, optional stroke."""
    if spacing == 0:
        bb = fnt.getbbox(text, stroke_width=stroke)
        w, h = bb[2] - bb[0] + pad * 2, bb[3] - bb[1] + pad * 2
        im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        d.text((pad - bb[0], pad - bb[1]), text, font=fnt, fill=fill, stroke_width=stroke, stroke_fill=stroke_fill)
        return im
    widths = [fnt.getlength(ch) for ch in text]
    asc, desc = fnt.getmetrics()
    w = int(sum(widths) + spacing * (len(text) - 1)) + pad * 2 + stroke * 2
    h = asc + desc + pad * 2 + stroke * 2
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    x = pad + stroke
    for ch, cw in zip(text, widths):
        if stroke > 0:
            d.text((x, pad + stroke), ch, font=fnt, fill=stroke_fill, stroke_width=stroke, stroke_fill=stroke_fill)
        d.text((x, pad + stroke), ch, font=fnt, fill=fill)
        x += cw + spacing
    return im


def gradient_fill_mask(mask, top, bottom):
    w, h = mask.size
    t = np.linspace(0, 1, h)[:, None, None]
    top = np.array(top, dtype=np.float32)[None, None, :]
    bottom = np.array(bottom, dtype=np.float32)[None, None, :]
    arr = (top * (1 - t) + bottom * t).astype(np.uint8)
    arr = np.repeat(arr, w, axis=1)
    out = Image.fromarray(arr, "RGBA")
    out.putalpha(mask)
    return out


def add_glow(layer, radius, strength=1.0, tint=None):
    """Glow behind a text layer; returns composited RGBA of size (w+2r, h+2r)."""
    w, h = layer.size
    r = radius * 3
    base = Image.new("RGBA", (w + 2 * r, h + 2 * r), (0, 0, 0, 0))
    a = layer.split()[3]
    col = tint or (255, 255, 255, 255)
    glow_src = Image.new("RGBA", layer.size, (0, 0, 0, 0))
    glow_src.putalpha(a)
    solid = Image.new("RGBA", layer.size, col)
    solid.putalpha(ImageChops.multiply(a, Image.new("L", layer.size, int(255 * strength))))
    base.paste(solid, (r, r))
    g1 = base.filter(ImageFilter.GaussianBlur(radius))
    g2 = base.filter(ImageFilter.GaussianBlur(radius * 0.35))
    out = Image.alpha_composite(g1, g2)
    out.alpha_composite(layer, (r, r))
    return out


def noise_field(w, h, scale=1, seed=0, blur=0.0):
    rng = np.random.default_rng(seed)
    small = rng.random((max(2, h // scale), max(2, w // scale))).astype(np.float32)
    if scale > 1:
        im = Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
        arr = np.asarray(im).astype(np.float32) / 255.0
    else:
        arr = rng.random((h, w)).astype(np.float32)
    if blur > 0:
        im = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(blur))
        arr = np.asarray(im).astype(np.float32) / 255.0
    return arr


def normal_map(height, strength=2.0):
    gx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * strength
    gy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * strength
    nz = np.ones_like(height)
    l = np.sqrt(gx * gx + gy * gy + nz * nz)
    nx, ny, nz = -gx / l, gy / l, nz / l
    rgb = np.stack([(nx * 0.5 + 0.5), (ny * 0.5 + 0.5), (nz * 0.5 + 0.5)], axis=-1)
    return Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), "RGB")


# ============================================================================
# TABLE TOPS
# ============================================================================
def table_base(w, h, top_col, mid_col, bot_col, grain=5.0, seed=3):
    y = np.linspace(0, 1, h)[:, None]
    x = np.linspace(0, 1, w)[None, :]
    # vertical + radial gentle gradient
    t = np.clip(0.25 + 0.5 * y + 0.35 * (1 - np.abs(x - 0.5) * 2) + 0.0 * x, 0, 1)
    top = np.array(top_col, dtype=np.float32); mid = np.array(mid_col, dtype=np.float32); bot = np.array(bot_col, dtype=np.float32)
    col = np.where(t[..., None] < 0.5, top + (mid - top) * (t[..., None] * 2), mid + (bot - mid) * ((t[..., None] - 0.5) * 2))
    n = noise_field(w, h, 1, seed) - 0.5
    n2 = noise_field(w, h, 24, seed + 3, 2.0) - 0.5
    col = col + (n * grain + n2 * grain * 2.2)[..., None]
    arr = np.clip(col, 0, 255).astype(np.uint8)
    return Image.fromarray(arr, "RGB")


def draw_table_markings(img, line_col, accent_col, style="classic"):
    w, h = img.size
    d = ImageDraw.Draw(img)
    # white perimeter lines + center line
    inset = 24
    lw = 24
    d.rectangle([inset, inset, w - inset, h - inset], outline=line_col, width=lw)
    cw = 8
    d.rectangle([w // 2 - cw // 2, inset, w // 2 + cw // 2, h - inset], fill=line_col)
    # corner brackets / small accents inside corners
    for (cx, cy, sx, sy) in [(inset, inset, 1, 1), (w - inset, inset, -1, 1), (inset, h - inset, 1, -1), (w - inset, h - inset, -1, -1)]:
        d.rectangle([cx + sx * 44 if sx > 0 else cx - 44 - 8, cy + sy * 44 if sy > 0 else cy - 44 - 8,
                     (cx + sx * 44 + 8) if sx > 0 else cx - 44, (cy + sy * 44 + 8) if sy > 0 else cy - 44], fill=accent_col)

    # center emblem
    lay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ld = ImageDraw.Draw(lay)
    em_col = (line_col[0], line_col[1], line_col[2], 46) if style != "neon" else (line_col[0], line_col[1], line_col[2], 120)
    f_big = font(F_COND_XBI, 360)
    f_med = font(F_COND_XBI, 112)
    f_small = font(F_COND_B, 46)
    f_sp = font(F_RAJ_B, 50)
    cx, cy = w // 2, h // 2
    ld.text((cx - 4, cy - 72), "TTH", font=f_big, fill=em_col, anchor="mm")
    ld.text((cx, cy + 118), "H I G H", font=f_med, fill=em_col, anchor="mm")
    # speed chevrons left/right of HIGH
    for sgn in (-1, 1):
        for i in range(3):
            x0 = cx + sgn * (245 + i * 44) + 20
            pts = [(x0, cy + 80), (x0 + sgn * 32, cy + 118), (x0, cy + 156)]
            ld.line(pts, fill=(line_col[0], line_col[1], line_col[2], 110 if style != "neon" else 190), width=14)
    # end markings
    ld.text((cx, 112), "T A B L E   T E N N I S   H I G H", font=f_sp, fill=(line_col[0], line_col[1], line_col[2], 100), anchor="mm")
    ld.text((cx, h - 112), "T A B L E   T E N N I S   H I G H", font=f_sp, fill=(line_col[0], line_col[1], line_col[2], 100), anchor="mm")
    img.alpha_composite(lay) if img.mode == "RGBA" else img.paste(Image.alpha_composite(img.convert("RGBA"), lay).convert("RGB"), (0, 0))
    return img


def gen_table_tops():
    w, h = 2048, 1152
    # classic royal blue
    img = table_base(w, h, (10, 46, 104), (16, 74, 156), (8, 44, 110), grain=4.2, seed=11)
    draw_table_markings(img, (243, 246, 252), (243, 246, 252), "classic")
    save(img, "table_classic.png")

    # midnight neon
    img = table_base(w, h, (6, 12, 26), (10, 22, 46), (6, 14, 30), grain=3.0, seed=13)
    # carbon weave overlay
    arr = np.asarray(img).astype(np.float32)
    yy, xx = np.mgrid[0:h, 0:w]
    weave = (np.sin((xx + yy) * 0.105) * np.sin((xx - yy) * 0.105)) * 4.0
    arr += weave[..., None]
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")
    draw_table_markings(img, (70, 232, 255), (255, 76, 190), "neon")
    # additional neon edge lines
    d = ImageDraw.Draw(img)
    d.rectangle([52, 52, w - 52, h - 52], outline=(255, 76, 190), width=5)
    save(img, "table_neon.png")
    # emission map for neon lines/emblems
    em = Image.new("RGB", (w, h), (0, 0, 0))
    d = ImageDraw.Draw(em)
    d.rectangle([24, 24, w - 24, h - 24], outline=(70, 232, 255), width=24)
    d.rectangle([w // 2 - 4, 24, w // 2 + 4, h - 24], fill=(70, 232, 255))
    d.rectangle([52, 52, w - 52, h - 52], outline=(255, 76, 190), width=5)
    em_l = Image.new("RGBA", (w, h), (0, 0, 0, 0)); ld = ImageDraw.Draw(em_l)
    ld.text((w // 2, h // 2 - 72), "TTH", font=font(F_COND_XBI, 360), fill=(40, 180, 235, 255), anchor="mm")
    ld.text((w // 2, h // 2 + 118), "H I G H", font=font(F_COND_XBI, 112), fill=(255, 70, 185, 255), anchor="mm")
    em.paste(em_l, (0, 0), em_l)
    save(em, "table_neon_emit.png")

    # sunset teal (brighter for beach lighting)
    img = table_base(w, h, (8, 74, 92), (18, 134, 140), (6, 76, 96), grain=4.0, seed=17)
    draw_table_markings(img, (252, 246, 232), (255, 202, 104), "classic")
    save(img, "table_sunset.png")


def gen_net():
    w, h = 512, 256
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    col = (236, 240, 248, 235)
    step = 16
    for x in range(0, w + 1, step):
        d.line([(x, 0), (x, h)], fill=col, width=2)
    for y in range(0, h + 1, step):
        d.line([(0, y), (w, y)], fill=col, width=2)
    save(img, "net.png")


# ============================================================================
# PADDLE RUBBER & WOOD
# ============================================================================
RUBBER_SKINS = [
    ("rubber_front_0.png", (196, 16, 30), (255, 225, 225)),
    ("rubber_front_1.png", (10, 170, 232), (240, 252, 255)),
    ("rubber_front_2.png", (255, 118, 18), (255, 250, 230)),
    ("rubber_front_3.png", (246, 190, 42), (60, 40, 10)),
    ("rubber_front_4.png", (136, 48, 228), (248, 240, 255)),
    ("rubber_front_5.png", (234, 238, 246), (255, 120, 30)),
]


def rubber_texture(base, ink, seed=1, dark=False):
    w = h = 512
    # pimple dot pattern
    yy, xx = np.mgrid[0:h, 0:w]
    dots = (np.sin(xx * math.pi / 9.0) * np.sin(yy * math.pi / 9.0))
    dots = (dots > 0.55).astype(np.float32)
    arr = np.zeros((h, w, 3), dtype=np.float32)
    arr[:, :] = np.array(base, dtype=np.float32)
    n = noise_field(w, h, 1, seed) - 0.5
    n2 = noise_field(w, h, 32, seed + 5, 1.5) - 0.5
    arr += (n * 9 + n2 * 14 + (dots - 0.5) * 14)[..., None]
    # edge vignette
    vy, vx = np.mgrid[-1:1:h * 1j, -1:1:w * 1j]
    v = np.clip(1.0 - 0.26 * (vx ** 2 + vy ** 2) ** 1.3, 0.6, 1.0)
    arr *= v[..., None]
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    # logo
    lay = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    ink_rgba = (*ink[:3], 210)
    d.text((w // 2, 190), "TTH", font=font(F_COND_XBI, 188), fill=ink_rgba, anchor="mm")
    d.text((w // 2, 302), "H I G H", font=font(F_COND_B, 54), fill=ink_rgba, anchor="mm")
    # small star and arcs
    for sgn in (-1, 1):
        d.arc([w // 2 + sgn * 190 - 64, 250 - 64, w // 2 + sgn * 190 + 64, 250 + 64], 0, 360, fill=(*ink[:3], 120), width=5)
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        r = 20 if i % 2 == 0 else 9
        pts.append((w // 2 + 252 + r * math.cos(a), 240 + r * math.sin(a)))
    d.polygon(pts, fill=(*ink[:3], 190))
    d.text((w // 2, 378), "PRO SERIES", font=font(F_RAJ_B, 36), fill=(*ink[:3], 150), anchor="mm")
    img = Image.alpha_composite(img, lay)
    return img.convert("RGB")


def gen_rubbers():
    for i, (name, base, ink) in enumerate(RUBBER_SKINS):
        save(rubber_texture(base, ink, seed=30 + i), name)
    # black back rubber with subtle charcoal logo
    save(rubber_texture((26, 27, 32), (140, 148, 165), seed=50), "rubber_back.png")
    # pimple normal map tileable (32 pimples across)
    w = h = 512
    yy, xx = np.mgrid[0:h, 0:w]
    px, py = (xx % 16) / 16.0 - 0.5, (yy % 16) / 16.0 - 0.5
    d = np.sqrt(px * px + py * py)
    hmap = np.clip(1.0 - d * 3.2, 0, 1) ** 0.7
    nm = normal_map(hmap.astype(np.float32), 1.6)
    save(nm, "rubber_normal.png")
    # wood textures
    save(wood_texture(256, 512, (182, 120, 62), (118, 70, 34), vertical=True, seed=4), "wood_handle.png")
    save(wood_texture(512, 512, (206, 160, 102), (150, 104, 60), vertical=True, seed=6), "wood_blade.png")
    # subtle fabric normal + jersey micro texture
    fh = noise_field(512, 512, 2, 77)
    yy, xx = np.mgrid[0:512, 0:512]
    weave = 0.5 + 0.25 * np.sin(xx * math.pi / 4.0) * np.sin(yy * math.pi / 4.0)
    hmap = 0.5 * weave + 0.5 * fh
    save(normal_map(hmap.astype(np.float32), 0.9), "fabric_normal.png")


def wood_texture(w, h, c1, c2, vertical=True, seed=1):
    rng = np.random.default_rng(seed)
    arr = np.zeros((h, w, 3), dtype=np.float32)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    if not vertical:
        xx, yy = yy, xx
        ww, hh = h, w
    else:
        ww, hh = w, h
    base = np.array(c1, dtype=np.float32); dark = np.array(c2, dtype=np.float32)
    # grain waves along the length (y)
    warp = noise_field(w, h, 64, seed + 9, 2.0) if vertical else noise_field(h, w, 64, seed + 9, 2.0)
    if not vertical:
        warp = warp.T
    for i in range(3):
        freq = 0.06 * (i + 1) + 0.02
        g = 0.5 + 0.5 * np.sin((xx * freq * 2.2) + np.sin(yy * 0.012 * (i + 1)) * 2.5 + warp * 7.0 + i * 1.7)
        g = g ** (1.2 + i * 0.4)
        mix = (0.34 - i * 0.07) * g
        arr += (dark - c1) * 0  # noop
        if i == 0:
            arr += base[None, None, :] * (1 - mix[..., None] * 2.0) + dark[None, None, :] * (mix[..., None] * 2.0)
    # fine pore streaks
    pore = noise_field(w, h, 1, seed + 2) - 0.5
    arr += pore[..., None] * 14
    # darken edges slightly
    ex = np.abs(xx / max(1.0, w - 1) - 0.5) * 2
    arr *= (1.0 - 0.15 * ex ** 2)[..., None]
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")


def gen_ball():
    w, h = 512, 256
    img = Image.new("RGB", (w, h), (244, 243, 238))
    arr = np.asarray(img).astype(np.float32)
    n = noise_field(w, h, 1, 55) - 0.5
    arr += n[..., None] * 5
    # subtle seam line at equator
    arr[h // 2 - 1:h // 2 + 1, :, :] -= 10
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(img)
    for cx in (128, 384):
        d.ellipse([cx - 46, 44, cx + 46, 136], outline=(255, 120, 24), width=7)
        d.text((cx, 82), "TTH", font=font(F_COND_XBI, 44), fill=(20, 30, 60), anchor="mm")
        d.text((cx, 116), "HIGH 40+", font=font(F_COND_B, 20), fill=(255, 120, 24), anchor="mm")
        # star dots
        for k in (-1, 1):
            d.ellipse([cx + k * 62 - 5, 86, cx + k * 62 + 5, 96], fill=(255, 120, 24))
    save(img.convert("RGB"), "ball.png")


# ============================================================================
# FLOORS
# ============================================================================
def gen_floors():
    w = 1024
    # --- neon rooftop concrete
    yy, xx = np.mgrid[0:w, 0:w].astype(np.float32)
    base = np.zeros((w, w, 3), dtype=np.float32)
    n1 = noise_field(w, w, 64, 21, 1.5) - 0.5
    n2 = noise_field(w, w, 8, 22, 0.6) - 0.5
    n3 = noise_field(w, w, 1, 23) - 0.5
    base[:, :] = (26, 32, 48)
    base += (n1 * 30 + n2 * 14 + n3 * 7)[..., None] * np.array([0.9, 1.0, 1.2])
    # tile seams
    seams = ((xx % 512) < 4) | ((yy % 512) < 4)
    base[seams] *= 0.45
    highlight = ((xx % 512) >= 4) & ((xx % 512) < 7) | ((yy % 512) >= 4) & ((yy % 512) < 7)
    base[highlight] += 10
    # subtle puddle gloss variation handled by roughness map
    rough = 0.28 + (n1 * 0.5 + 0.5) * 0.45 - seams.astype(np.float32) * 0.1
    save(Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), "RGB"), "floor_concrete.png")
    save(Image.fromarray((np.clip(rough, 0.1, 1.0) * 255).astype(np.uint8), "L"), "floor_concrete_rough.png")
    save(normal_map((n2 * 0.7 + n3 * 0.3) + seams.astype(np.float32) * -0.4, 1.2), "floor_concrete_normal.png")

    # --- beach deck wood (planks horizontal, 8 planks of 128px)
    rng = np.random.default_rng(31)
    arr = np.zeros((w, w, 3), dtype=np.float32)
    plank_h = 128
    palettes = [(150, 98, 56), (166, 112, 66), (136, 86, 48), (176, 122, 74), (144, 92, 52), (158, 104, 60)]
    u = noise_field(w, w, 1, 41) - 0.5
    u2 = noise_field(w, w, 16, 42, 1.0) - 0.5
    for row in range(w // plank_h):
        col = np.array(palettes[row % len(palettes)], dtype=np.float32)
        y0, y1 = row * plank_h, (row + 1) * plank_h
        yy_l, xx_l = np.mgrid[0:plank_h, 0:w].astype(np.float32)
        grain = 0.5 + 0.5 * np.sin(xx_l * 0.028 + np.sin(yy_l * 0.03 + row) * 2.2 + u2[y0:y1] * 9 + row * 1.3)
        grain = grain ** 1.6
        band = col[None, None, :] * (0.82 + 0.26 * grain[..., None]) + (u[y0:y1] * 16 + u2[y0:y1] * 10)[..., None]
        # plank end joints staggered
        joint_x = (row * 337 + 120) % w
        jmask = (np.abs(xx_l - joint_x) < 3)
        band[jmask] *= 0.45
        # gaps
        band[:4, :, :] *= 0.35
        band[-3:, :, :] *= 0.55
        arr[y0:y1] = band
    save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB"), "floor_wood.png")

    # --- beach sand
    w2 = 1024
    yy, xx = np.mgrid[0:w2, 0:w2].astype(np.float32)
    n = noise_field(w2, w2, 64, 61, 1.2) - 0.5
    n2 = noise_field(w2, w2, 2, 62) - 0.5
    ripples = 0.5 + 0.5 * np.sin(yy * 0.09 + np.sin(xx * 0.015) * 3.0 + n * 8.0)
    col = np.zeros((w2, w2, 3), dtype=np.float32)
    col[:, :] = (216, 180, 124)
    col += (ripples * 18 + n * 26 + n2 * 26)[..., None] * np.array([1.0, 0.92, 0.78])
    save(Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB"), "sand.png")
    save(normal_map(ripples * 0.7 + n * 0.8 + n2 * 0.15, 1.1), "sand_normal.png")

    # --- grand slam court (2048)
    s = 2048
    yy, xx = np.mgrid[0:s, 0:s].astype(np.float32)
    r = np.sqrt((xx - s / 2) ** 2 + (yy - s / 2) ** 2) / (s / 2)
    base = np.zeros((s, s, 3), dtype=np.float32)
    base[:, :] = (10, 34, 84)
    n1 = noise_field(s, s, 64, 71, 1.5) - 0.5
    n2 = noise_field(s, s, 2, 72) - 0.5
    base += (n1 * 24 + n2 * 6)[..., None] * np.array([0.8, 0.95, 1.25])
    base *= (1.06 - 0.26 * np.clip(r, 0, 1)[..., None] ** 1.6)
    img = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    overlay = Image.new("RGBA", (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(overlay)
    gold = (246, 196, 92, 210); white = (238, 242, 250, 190)
    cx = cy = s // 2
    # outer circles
    d.ellipse([cx - 760, cy - 760, cx + 760, cy + 760], outline=(246, 196, 92, 80), width=8)
    d.ellipse([cx - 690, cy - 690, cx + 690, cy + 690], outline=(246, 196, 92, 150), width=22)
    d.ellipse([cx - 640, cy - 640, cx + 640, cy + 640], outline=(238, 242, 250, 60), width=5)
    # center emblem
    d.text((cx, cy - 150), "TTH", font=font(F_COND_XBI, 600), fill=(246, 196, 92, 60), anchor="mm")
    d.text((cx, cy + 190), "H I G H", font=font(F_COND_XBI, 170), fill=(238, 242, 250, 110), anchor="mm")
    # stars around ring
    for i in range(16):
        a = 2 * math.pi * i / 16
        px, py = cx + 665 * math.cos(a), cy + 665 * math.sin(a)
        pts = []
        for k in range(10):
            ang = -math.pi / 2 + k * math.pi / 5
            rr = 20 if k % 2 == 0 else 9
            pts.append((px + rr * math.cos(ang), py + rr * math.sin(ang)))
        d.polygon(pts, fill=(246, 196, 92, 190) if i % 2 == 0 else (238, 242, 250, 120))
    # court boundary lines
    for inset, wdt, colr in [(170, 12, (238, 242, 250, 120)), (200, 4, (246, 196, 92, 120)), (300, 8, (238, 242, 250, 50))]:
        d.rectangle([inset, inset, s - inset, s - inset], outline=colr, width=wdt)
    # side text blocks
    d.text((cx, 270 - 200), "", font=font(F_COND_XBI, 100), fill=white, anchor="mm")
    img = Image.alpha_composite(img, overlay).convert("RGB")
    # subtle gold sheen streak
    arr = np.asarray(img).astype(np.float32)
    streak = np.exp(-(((xx - yy * 0.7 - 260) / 190.0) ** 2)) * 10
    arr += streak[..., None] * np.array([1.0, 0.9, 0.7])
    save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB"), "floor_court.png")


# ============================================================================
# CITY WINDOWS / NEON SIGNS / BOARDS
# ============================================================================
def gen_city_windows():
    w, h = 256, 512
    variants = [
        ("city_windows_a.png", (255, 214, 140), (255, 170, 80), 0.42, (12, 16, 32)),
        ("city_windows_b.png", (120, 225, 255), (255, 90, 190), 0.36, (8, 12, 28)),
        ("city_windows_c.png", (255, 228, 170), (140, 200, 255), 0.50, (14, 14, 26)),
    ]
    rng = random.Random(5)
    for name, c1, c2, density, bg in variants:
        img = Image.new("RGB", (w, h), bg)
        d = ImageDraw.Draw(img)
        cols, rows = 8, 20
        cw, ch = w // cols, h // rows
        for r in range(rows):
            floor_lit = rng.random() < 0.85
            for c in range(cols):
                x0, y0 = c * cw + 5, r * ch + 5
                x1, y1 = x0 + cw - 10, y0 + ch - 11
                if floor_lit and rng.random() < density:
                    col = c1 if rng.random() < 0.78 else c2
                    k = rng.uniform(0.65, 1.0)
                    cc = tuple(int(v * k) for v in col)
                    d.rectangle([x0, y0, x1, y1], fill=cc)
                    # blinds / interior shadow
                    if rng.random() < 0.4:
                        d.rectangle([x0, y0, x1, y0 + (y1 - y0) // 3], fill=tuple(int(v * 0.55) for v in cc))
                else:
                    d.rectangle([x0, y0, x1, y1], fill=tuple(min(255, int(v * 1.2 + 4)) for v in bg))
        save(img, name)


def neon_sign(text, fname, size, col, glow_col, w, h, spacing=0, border=None, bg=(6, 10, 22, 255), vertical=False, sub=None, italic=False):
    img = Image.new("RGBA", (w, h), bg)
    d = ImageDraw.Draw(img)
    if border:
        d.rounded_rectangle([10, 10, w - 10, h - 10], radius=28, outline=border, width=6)
        d.rounded_rectangle([22, 22, w - 22, h - 22], radius=20, outline=(*border[:3], 120), width=2)
    if vertical:
        fnt = font(fname, size)
        chars = list(text)
        layers = []
        for ch in chars:
            lay = draw_text_layer(ch, fnt, col, pad=8, stroke=4, stroke_fill=col)
            glow = add_glow(lay, 18, 0.9, glow_col)
            if glow.size[0] > w - 30:
                k = (w - 30) / glow.size[0]
                glow = glow.resize((int(glow.size[0] * k), int(glow.size[1] * k)), Image.LANCZOS)
            layers.append(glow)
        total = sum(l.size[1] for l in layers) + spacing * (len(layers) - 1)
        y = (h - total) // 2
        for glow in layers:
            img.alpha_composite(glow, ((w - glow.size[0]) // 2, y))
            y += glow.size[1] + spacing
    else:
        fnt = font(fname, size)
        lay = draw_text_layer(text, fnt, col, pad=30, spacing=spacing, stroke=3, stroke_fill=col)
        if lay.size[0] > w - 40:
            k = (w - 40) / lay.size[0]
            lay = lay.resize((int(lay.size[0] * k), int(lay.size[1] * k)), Image.LANCZOS)
        glow = add_glow(lay, 20, 1.0, glow_col)
        if glow.size[0] > w + 100 or glow.size[1] > h + 100:
            k = min((w + 80) / glow.size[0], (h + 80) / glow.size[1])
            glow = glow.resize((int(glow.size[0] * k), int(glow.size[1] * k)), Image.LANCZOS)
        ypos = (h - glow.size[1]) // 2 - (18 if sub else 0)
        img.alpha_composite(glow, ((w - glow.size[0]) // 2, ypos))
        if sub:
            sf = font(F_RAJ_B, int(size * 0.36))
            sl = draw_text_layer(sub, sf, (240, 246, 255, 235), pad=10, spacing=8)
            img.alpha_composite(sl, ((w - sl.size[0]) // 2, h - sl.size[1] - 34))
    return img


def gen_neon_signs():
    cyan = (120, 240, 255, 255); pink = (255, 96, 196, 255); yellow = (255, 220, 90, 255); white = (245, 248, 255, 255)
    save(neon_sign("TTH HIGH", F_COND_XBI, 190, white, cyan, 1024, 320, spacing=4, border=(60, 220, 255, 255), sub="TABLE TENNIS  ·  TOKYO 2088"), "neon_tth_high.png")
    save(neon_sign("SPIN CITY", F_COND_XBI, 168, pink, pink, 1024, 300, spacing=2, border=(255, 96, 196, 255), sub="OPEN 24 HOURS"), "neon_spin_city.png")
    save(neon_sign("HIGH GEAR", F_COND_XBI, 170, yellow, (255, 150, 40, 255), 1024, 280, spacing=2, border=(255, 190, 60, 255)), "neon_high_gear.png")
    save(neon_sign("卓球", F_CJK, 150, (255, 240, 250, 255), pink, 300, 720, spacing=26, border=(255, 96, 196, 255), vertical=True), "neon_cjk_pingpong.png")
    save(neon_sign("東京", F_CJK, 140, (180, 250, 255, 255), cyan, 300, 560, spacing=22, border=(60, 220, 255, 255), vertical=True), "neon_cjk_tokyo.png")
    save(neon_sign("NO LIMITS", F_COND_XBI, 170, cyan, (0, 160, 255, 255), 1024, 300, spacing=4, border=(60, 220, 255, 255)), "neon_no_limits.png")
    save(neon_sign("COSTA SOL", F_COND_XBI, 180, (255, 246, 214, 255), (255, 140, 70, 255), 1024, 320, spacing=4, border=(255, 190, 100, 255), sub="BEACH OPEN  ·  SUNSET SERIES"), "sign_costa_sol.png")
    save(neon_sign("GRAND SLAM", F_COND_XBI, 190, (255, 236, 190, 255), (255, 190, 80, 255), 1024, 320, spacing=4, border=(255, 200, 96, 255), sub="WORLD FINALS  ·  TTH HIGH"), "sign_grand_slam.png")
    save(neon_sign("RISE TO THE TOP", F_COND_XBI, 150, (240, 248, 255, 255), (90, 190, 255, 255), 1024, 260, spacing=3, border=(90, 190, 255, 255)), "sign_rise.png")

    # scrolling LED fascia strip (tileable horizontally, two centred copies per tile)
    def led_tile(name, txt, col, border, font_size=88, height=160):
        w, h = 2048, height
        img = Image.new("RGB", (w, h), (6, 9, 18))
        d = ImageDraw.Draw(img)
        size = font_size
        fnt = font(F_COND_XBI, size)
        while d.textlength(txt, font=fnt) > 980 and size > 40:
            size -= 2; fnt = font(F_COND_XBI, size)
        for cx in (512, 1536):
            d.text((cx, h // 2 - 4), txt, font=fnt, fill=col, anchor="mm")
        if border:
            d.rectangle([0, 0, w - 1, h - 1], outline=border, width=8)
            d.rectangle([10, 10, w - 11, h - 11], outline=(*border[:3],), width=2)
        arr = np.asarray(img).astype(np.float32)
        yy, xx = np.mgrid[0:h, 0:w]
        mask = (0.68 + 0.32 * ((np.sin(xx * math.pi / 4.0) * 0.5 + 0.5) * (np.sin(yy * math.pi / 4.0) * 0.5 + 0.5)))
        arr *= mask[..., None]
        save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB"), name)

    led_tile("led_fascia.png", "TTH HIGH  ★  RISE TO THE TOP  ★", (255, 208, 90), None, 86)
    led_tile("led_board_neon.png", "TTH HIGH  ★  NEON ROOFTOP  ★  TOKYO 2088  ★", (120, 240, 255), (255, 96, 196), 82)
    led_tile("led_board_beach.png", "COSTA SOL  ★  TTH HIGH  ★  BEACH OPEN  ★", (255, 238, 196), (40, 190, 190), 82)
    led_tile("led_board_grand.png", "GRAND SLAM FINALS  ★  TTH HIGH  ★  WORLD CHAMPIONSHIP  ★", (250, 222, 148), (220, 80, 70), 80)


def gen_logo_and_icon():
    # ---------------- main logo lockup (transparent 1600x700)
    W, H = 1600, 700
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sl = Image.new("RGBA", (W, H), (0, 0, 0, 0)); sd = ImageDraw.Draw(sl)
    for (x0, y0, x1, y1, col, wd) in [
        (80, 560, 430, 390, (0, 200, 255, 90), 18), (150, 610, 560, 390, (0, 140, 255, 60), 16),
        (1040, 250, 1500, 250, (0, 200, 255, 80), 10), (1080, 290, 1460, 290, (255, 170, 60, 60), 8),
    ]:
        sd.line([(x0, y0), (x1, y1)], fill=col, width=wd)
    img.alpha_composite(sl)

    f_head = font(F_RAJ_B, 76)
    head = draw_text_layer("TABLE TENNIS", f_head, (238, 246, 255, 245), pad=16, spacing=22)
    hx = (W - head.size[0]) // 2; hy0 = 14
    img.alpha_composite(head, (hx, hy0))
    d = ImageDraw.Draw(img)
    hy = hy0 + 30 + head.size[1] // 2
    d.line([(90, hy), (hx - 26, hy)], fill=(90, 220, 255, 200), width=4)
    d.line([(hx + head.size[0] + 26, hy), (W - 90, hy)], fill=(90, 220, 255, 200), width=4)

    # HIGH gradient extruded text, fitted to 470px height
    f_high = font(F_COND_XBI, 420)
    mask_high = text_mask("HIGH", f_high, pad=36, spacing=8)
    mw, mh = mask_high.size
    grad = gradient_fill_mask(mask_high, (255, 255, 255, 255), (96, 224, 255, 255))
    solid_navy = Image.new("RGBA", (mw, mh), (8, 20, 48, 255)); solid_navy.putalpha(mask_high)
    solid_blue = Image.new("RGBA", (mw, mh), (18, 104, 232, 255)); solid_blue.putalpha(mask_high)
    stroke_mask = mask_high.filter(ImageFilter.MaxFilter(21))
    stroke_img = Image.new("RGBA", (mw, mh), (5, 12, 30, 255)); stroke_img.putalpha(stroke_mask)
    ext = Image.new("RGBA", (mw + 44, mh + 44), (0, 0, 0, 0))
    for off in range(22, 0, -2):
        layer = solid_blue if off > 8 else solid_navy
        ext.alpha_composite(layer, (20 + off, 20 + off))
    ext.alpha_composite(stroke_img, (20, 20))
    ext.alpha_composite(grad, (20, 20))
    # crisp outline around gradient
    stroke_only = ImageChops.subtract(mask_high.filter(ImageFilter.MaxFilter(13)), mask_high)
    so = Image.new("RGBA", (mw, mh), (6, 14, 36, 255)); so.putalpha(stroke_only)
    ext.alpha_composite(so, (20, 20))
    ext.alpha_composite(grad, (20, 20))
    target_h = 468
    k = target_h / ext.size[1]
    ext_s = ext.resize((int(ext.size[0] * k), target_h), Image.LANCZOS)
    x_high = (W - ext_s.size[0]) // 2 - 50
    y_high = 128
    img.alpha_composite(ext_s, (x_high, y_high))

    # orange ball + speed trail to the right of HIGH
    ball_x = min(W - 108, x_high + ext_s.size[0] + 6)
    ball_y = y_high + 86
    ball_r = 62
    trail = Image.new("RGBA", (W, H), (0, 0, 0, 0)); td = ImageDraw.Draw(trail)
    for i in range(4):
        yv = ball_y - 78 + i * 34
        td.rounded_rectangle([ball_x - 300 - i * 20, yv, ball_x - 90 - i * 10, yv + 12], radius=6, fill=(255, 130, 40, 45 + i * 26))
    img.alpha_composite(trail)
    bb = Image.new("RGBA", (W, H), (0, 0, 0, 0)); bd = ImageDraw.Draw(bb)
    bd.ellipse([ball_x - ball_r, ball_y - ball_r, ball_x + ball_r, ball_y + ball_r], fill=(255, 125, 28, 255), outline=(255, 238, 224, 255), width=7)
    bd.arc([ball_x - ball_r * 0.72, ball_y - ball_r * 0.1, ball_x + ball_r * 0.72, ball_y + ball_r * 1.7], 205, 335, fill=(176, 58, 8, 210), width=7)
    bd.ellipse([ball_x - 38, ball_y - 40, ball_x - 8, ball_y - 10], fill=(255, 232, 204, 160))
    img.alpha_composite(bb)

    f_tag = font(F_RAJ_B, 50)
    tag = draw_text_layer("RISE TO THE TOP", f_tag, (246, 204, 96, 255), pad=12, spacing=14)
    img.alpha_composite(tag, (96, 612))
    d = ImageDraw.Draw(img)
    # small accent caption right
    f_cap = font(F_RAJ_SB, 34)
    cap = draw_text_layer("MOBILE CHAMPIONSHIP SERIES", f_cap, (190, 232, 255, 200), pad=10, spacing=6)
    img.alpha_composite(cap, (W - cap.size[0] - 88, 622))
    save(img, "logo_tth_high.png")
    save(img, "logo_tth_high.png", SPR)

    # ---------------- emblem (512)
    E = 512
    em = Image.new("RGBA", (E, E), (0, 0, 0, 0)); d = ImageDraw.Draw(em)
    d.ellipse([12, 12, E - 12, E - 12], fill=(8, 22, 52, 255), outline=(92, 228, 255, 255), width=16)
    d.ellipse([40, 40, E - 40, E - 40], outline=(255, 255, 255, 70), width=4)
    band = Image.new("RGBA", (E, E), (0, 0, 0, 0)); bd = ImageDraw.Draw(band)
    bd.polygon([(80, 380), (360, 90), (440, 90), (160, 380)], fill=(20, 120, 235, 230))
    bd.polygon([(120, 420), (420, 100), (450, 100), (150, 420)], fill=(255, 120, 40, 230))
    maskc = Image.new("L", (E, E), 0); ImageDraw.Draw(maskc).ellipse([30, 30, E - 30, E - 30], fill=255)
    em.paste(Image.alpha_composite(em, band), (0, 0), maskc)
    d = ImageDraw.Draw(em)
    d.text((E // 2, 226), "TTH", font=font(F_COND_XBI, 168), fill=(255, 255, 255, 255), anchor="mm")
    d.text((E // 2, 328), "HIGH", font=font(F_COND_XBI, 104), fill=(255, 208, 96, 255), anchor="mm")
    d.arc([86, 86, E - 86, E - 86], 200, 250, fill=(255, 208, 96, 255), width=8)
    save(em, "emblem_tth.png")
    save(em, "emblem_tth.png", SPR)
    emw = Image.new("RGBA", (E, E), (255, 255, 255, 0)); emw.putalpha(em.split()[3])
    save(emw, "emblem_white.png", SPR)

    # ---------------- app icon 1024
    S = 1024
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    t = (xx / S * 0.55 + yy / S * 0.45)
    c1 = np.array((8, 20, 54), dtype=np.float32); c2 = np.array((10, 88, 190), dtype=np.float32); c3 = np.array((10, 170, 225), dtype=np.float32)
    col = np.where(t[..., None] < 0.55, c1 + (c2 - c1) * (t[..., None] / 0.55), c2 + (c3 - c2) * ((t[..., None] - 0.55) / 0.45))
    r = np.sqrt((xx - S * 0.72) ** 2 + (yy - S * 0.25) ** 2) / S
    col += np.clip(1 - r * 2.0, 0, 1)[..., None] * np.array((40, 120, 180))
    stripe = ((xx * 0.8 + yy) % 150) < 22
    col[stripe & (t > 0.3)] += np.array((0, 35, 60))
    icon = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    paddle = Image.new("RGBA", (S, S), (0, 0, 0, 0)); pd = ImageDraw.Draw(paddle)
    pd.ellipse([150, 150, 650, 720], fill=(245, 248, 255, 255), outline=(10, 26, 62, 255), width=26)
    pd.ellipse([215, 220, 585, 660], fill=(236, 56, 46, 255))
    pd.ellipse([265, 275, 535, 610], fill=(208, 30, 34, 255))
    pd.text((400, 438), "TTH", font=font(F_COND_XBI, 190), fill=(255, 255, 255, 235), anchor="mm")
    pd.rounded_rectangle([470, 650, 610, 920], radius=36, fill=(228, 172, 104, 255), outline=(10, 26, 62, 255), width=22)
    pd.rounded_rectangle([500, 750, 582, 900], radius=24, fill=(10, 26, 62, 255))
    pd.rounded_rectangle([520, 790, 562, 860], radius=12, fill=(90, 228, 255, 255))
    paddle = paddle.rotate(-28, resample=Image.BICUBIC, center=(420, 480))
    icon.alpha_composite(paddle)
    bx, by, br = 760, 520, 128
    d = ImageDraw.Draw(icon)
    d.ellipse([bx - br - 14, by - br - 14, bx + br + 14, by + br + 14], fill=(255, 255, 255, 255))
    d.ellipse([bx - br, by - br, bx + br, by + br], fill=(255, 128, 26, 255))
    d.arc([bx - br * 0.8, by - br * 0.4, bx + br * 0.8, by + br * 1.5], 200, 340, fill=(190, 62, 8, 255), width=12)
    d.ellipse([bx - 66, by - 72, bx - 14, by - 20], fill=(255, 226, 190, 180))
    for i in range(3):
        d.arc([170 - i * 28, 320 - i * 28, 760 + i * 15, 860 + i * 15], 150, 205, fill=(120, 238, 255, 200 - i * 50), width=14)
    f = font(F_COND_XBI, 205)
    hi = draw_text_layer("HIGH", f, (255, 255, 255, 255), pad=14, spacing=4, stroke=9, stroke_fill=(6, 16, 40, 255))
    icon.alpha_composite(hi, ((S - hi.size[0]) // 2 + 30, 760))
    icon = icon.convert("RGB")
    save(icon, "app_icon_1024.png")
    save(icon.resize((512, 512), Image.LANCZOS), "app_icon_512.png", SPR)


def gen_jersey_decals():
    for n in range(0, 10):
        S = 512
        im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        f = font(F_COND_XBI, 430)
        d.text((S // 2 + 8, S // 2 + 14), str(n), font=f, fill=(4, 10, 26, 170), anchor="mm")
        d.text((S // 2, S // 2), str(n), font=f, fill=(255, 255, 255, 245), anchor="mm")
        save(im, f"num_{n}.png")


def gen_misc():
    # generic fine noise normal for glossy floors
    n = noise_field(512, 512, 2, 5, 0.4)
    save(normal_map(n, 0.7), "micro_normal.png")
    # crowd spectator "kit" textures not needed
    # stage/scoreboard sponsor panels
    for name, text, c1, c2 in [
        ("sponsor_high.png", "HIGH", (255, 200, 80), (255, 120, 50)),
        ("sponsor_tth.png", "TTH", (110, 235, 255), (30, 150, 255)),
        ("sponsor_spin.png", "SPIN", (255, 110, 200), (160, 70, 255)),
    ]:
        w, h = 1024, 256
        im = Image.new("RGB", (w, h), (8, 12, 24)); d = ImageDraw.Draw(im)
        d.rectangle([8, 8, w - 8, h - 8], outline=c1, width=8)
        d.text((w // 2, h // 2), text * 3, font=font(F_COND_XBI, 132), fill=c1, anchor="mm")
        save(im, name)


if __name__ == "__main__":
    gen_table_tops()
    gen_net()
    gen_rubbers()
    gen_ball()
    gen_floors()
    gen_city_windows()
    gen_neon_signs()
    gen_logo_and_icon()
    gen_jersey_decals()
    gen_misc()
    print("TEXTURES DONE")
