"""Crisp, chunky natural-theme UI sprites (Chroma-inspired clarity, natural palette).
Outputs 9-slice buttons, cards, chips, orbs, bars and brand emblem to Resources/Sprites/UI.
"""
import os
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Sprites", "UI")
FONTS = os.path.join(ROOT, "ArtSource", "downloads", "fonts")
os.makedirs(OUT, exist_ok=True)


def hx(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def save(im, name):
    im.save(os.path.join(OUT, name), "PNG")
    print("UI", name, im.size)


def vgrad(w, h, stops):
    """stops: list of (pos 0..1, rgb)"""
    arr = np.zeros((h, w, 3), dtype=np.float32)
    ys = np.linspace(0, 1, h)
    for i in range(len(stops) - 1):
        p0, c0 = stops[i]; p1, c1 = stops[i + 1]
        c0 = np.array(c0, dtype=np.float32); c1 = np.array(c1, dtype=np.float32)
        m = (ys >= p0) & (ys <= p1)
        t = np.clip((ys[m] - p0) / max(1e-6, p1 - p0), 0, 1)[:, None]
        arr[m] = (c0[None, :] + (c1 - c0)[None, :] * t)[:, None, :]
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")


def rounded_mask(size, radius, ss=4):
    S = size * ss
    m = Image.new("L", (S, S), 0)
    d = ImageDraw.Draw(m)
    d.rounded_rectangle([0, 0, S - 1, S - 1], radius=radius * ss, fill=255)
    return m.resize((size, size), Image.LANCZOS)


def gradient_round_rect(size, box, radius, stops, ss=4):
    """Return RGBA of rounded rect box=(x0,y0,x1,y1) filled with vertical gradient."""
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    g = vgrad(w * ss, h * ss, stops)
    mask = Image.new("L", (w * ss, h * ss), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, w * ss - 1, h * ss - 1], radius=radius * ss, fill=255)
    g.putalpha(mask)
    g = g.resize((w, h), Image.LANCZOS)
    layer = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    layer.paste(g, (x0, y0))
    return layer


def make_chunky_button(name, top, mid, dark, lip, outline, highlight, size=128, radius=26, lip_h=10, inset=2, border=38):
    ss = 4
    S = size * ss
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # outer outline (full rounded rect)
    d.rounded_rectangle([inset * ss, inset * ss, (size - inset) * ss - 1, (size - inset) * ss - 1], radius=radius * ss, fill=outline)
    im = im.resize((size, size), Image.LANCZOS)
    # lip layer (slightly inset from outline)
    lip_layer = gradient_round_rect(size, (inset + 2, inset + 2, size - inset - 2, size - inset - 2), radius - 2,
                                    [(0, lip), (1, tuple(max(0, c - 12) for c in lip))], ss)
    im = Image.alpha_composite(im, lip_layer)
    # face layer (gradient), ends lip_h above the bottom of outline
    face_box = (inset + 2, inset + 2, size - inset - 2, size - inset - 2 - lip_h)
    face = gradient_round_rect(size, face_box, radius - 2,
                               [(0.0, top), (0.42, mid), (1.0, dark)], ss)
    im = Image.alpha_composite(im, face)
    # highlight / gloss overlay
    S = size * ss
    ov = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    # top inner highlight stroke
    od.rounded_rectangle([(inset + 6) * ss, (inset + 5) * ss, (size - inset - 6) * ss, (face_box[3] - 5) * ss], radius=(radius - 6) * ss, outline=highlight + (190,), width=int(2.2 * ss))
    # glossy top band
    od.rounded_rectangle([(inset + 7) * ss, (inset + 7) * ss, (size - inset - 7) * ss, (inset + 7 + 28) * ss], radius=(radius - 8) * ss, fill=(255, 255, 255, 28))
    ov = ov.resize((size, size), Image.LANCZOS)
    # mask overlay to face shape so highlight doesn't spill on lip
    fm = Image.new("L", (size * ss, size * ss), 0)
    ImageDraw.Draw(fm).rounded_rectangle([(inset + 2) * ss, (inset + 2) * ss, (size - inset - 2) * ss, face_box[3] * ss], radius=(radius - 2) * ss, fill=255)
    fm = fm.resize((size, size), Image.LANCZOS)
    ov_a = np.asarray(ov).copy()
    ov_a[..., 3] = (ov_a[..., 3].astype(np.float32) * (np.asarray(fm, dtype=np.float32) / 255.0)).astype(np.uint8)
    im = Image.alpha_composite(im, Image.fromarray(ov_a, "RGBA"))
    save(im, name + ".png")


def make_card(name, top, bottom, border_col, lip, radius=26, lip_h=5, border=36):
    size = 128
    ss = 4
    S = size * ss
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([2 * ss, 2 * ss, (size - 2) * ss - 1, (size - 2) * ss - 1], radius=radius * ss, fill=border_col)
    im = im.resize((size, size), Image.LANCZOS)
    lip_layer = gradient_round_rect(size, (4, 4, size - 4, size - 4), radius - 2, [(0, lip), (1, tuple(max(0, c - 10) for c in lip))], ss)
    im = Image.alpha_composite(im, lip_layer)
    face = gradient_round_rect(size, (4, 4, size - 4, size - 4 - lip_h), radius - 2, [(0, top), (0.55, tuple(int((a + b) / 2) for a, b in zip(top, bottom))), (1, bottom)], ss)
    im = Image.alpha_composite(im, face)
    # subtle top highlight
    ov = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(ov).rounded_rectangle([10 * ss, 7 * ss, (size - 10) * ss, 30 * ss], radius=(radius - 8) * ss, fill=(255, 255, 255, 20))
    ov = ov.resize((size, size), Image.LANCZOS)
    fm = Image.new("L", (S, S), 0)
    ImageDraw.Draw(fm).rounded_rectangle([4 * ss, 4 * ss, (size - 4) * ss, (size - 4 - lip_h) * ss], radius=(radius - 2) * ss, fill=255)
    fm = fm.resize((size, size), Image.LANCZOS)
    a = np.asarray(ov).copy(); a[..., 3] = (a[..., 3].astype(np.float32) * (np.asarray(fm, dtype=np.float32) / 255.0)).astype(np.uint8)
    im = Image.alpha_composite(im, Image.fromarray(a, "RGBA"))
    save(im, name + ".png")


def make_chip(name, top, bottom, border_col, size=96, radius=28, border=28):
    ss = 4
    S = size * ss
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(im).rounded_rectangle([2 * ss, 2 * ss, (size - 2) * ss - 1, (size - 2) * ss - 1], radius=radius * ss, fill=border_col)
    im = im.resize((size, size), Image.LANCZOS)
    face = gradient_round_rect(size, (5, 5, size - 5, size - 5), radius - 3, [(0, top), (1, bottom)], ss)
    im = Image.alpha_composite(im, face)
    save(im, name + ".png")


def make_outline(name="ui_outline", color=(255, 255, 255, 255), radius=26, width=5):
    size = 128; ss = 4; S = size * ss
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(im).rounded_rectangle([2 * ss, 2 * ss, (size - 2) * ss - 1, (size - 2) * ss - 1], radius=radius * ss, outline=color, width=width * ss)
    im = im.resize((size, size), Image.LANCZOS)
    save(im, name + ".png")


def make_orb(name, top, mid, dark, lip, outline, highlight):
    size = 128; ss = 4; S = size * ss
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    inset = 4
    d.ellipse([inset * ss + 2 * ss, inset * ss, (size - inset) * ss - 1, (size - inset) * ss - 1 + 8 * ss], fill=outline)
    d.ellipse([(inset + 2.5) * ss, (inset + 2.5) * ss, (size - inset - 2.5) * ss - 1, (size - inset - 2.5) * ss - 1], fill=lip)
    im = im.resize((size, size), Image.LANCZOS)
    # face circle gradient
    w, h = size - 2 * (inset + 4), size - 2 * (inset + 4)
    g = vgrad(w * ss, h * ss, [(0, top), (0.5, mid), (1, dark)])
    mask = Image.new("L", (w * ss, h * ss), 0)
    ImageDraw.Draw(mask).ellipse([0, 0, w * ss - 1, h * ss - 1], fill=255)
    g.putalpha(mask)
    g = g.resize((w, h), Image.LANCZOS)
    layer = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    layer.paste(g, (inset + 4, inset + 4))
    im = Image.alpha_composite(im, layer)
    # highlight arc top left
    ov = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    od.arc([(inset + 10) * ss, (inset + 8) * ss, (size - inset - 10) * ss, (size - inset - 18) * ss], 200, 340, fill=highlight + (200,), width=int(4 * ss))
    # glossy top blob
    od.ellipse([(inset + 22) * ss, (inset + 12) * ss, (inset + 64) * ss, (inset + 32) * ss], fill=(255, 255, 255, 34))
    ov = ov.resize((size, size), Image.LANCZOS)
    im = Image.alpha_composite(im, ov)
    save(im, name + ".png")


def make_bars():
    # 48x48 rounded bar sprites: radius 10 with border 10 -> clean sliced bars at 20-30 px height
    for name, top, bot, edge in [("ui_bar_bg", (22, 50, 42), (14, 34, 29), (7, 22, 19)), ("ui_bar_fill", (255, 238, 150), (255, 190, 58), (214, 138, 22)),
                                 ("ui_bar_track", (238, 232, 218), (224, 216, 198), (186, 175, 150))]:
        size = 48; ss = 8; S = size * ss
        im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
        ImageDraw.Draw(im).rounded_rectangle([0, 0, S - 1, S - 1], radius=10 * ss, fill=edge)
        im = im.resize((size, size), Image.LANCZOS)
        face = gradient_round_rect(size, (2, 2, size - 2, size - 2), 8, [(0, top), (0.5, tuple(int((a + b) / 2) for a, b in zip(top, bot))), (1, bot)], ss)
        im = Image.alpha_composite(im, face)
        save(im, name + ".png")


def make_gradients():
    # gradient horizontal: transparent -> white
    w, h = 512, 8
    a = np.zeros((h, w, 4), dtype=np.uint8); a[:, :, :3] = 255
    x = np.linspace(0, 1, w)
    a[:, :, 3] = (np.clip(x ** 1.25, 0, 1) * 255).astype(np.uint8)[None, :]
    save(Image.fromarray(a, "RGBA"), "ui_grad_h.png")
    # vertical white fade transparent top -> white bottom
    w, h = 8, 256
    a = np.zeros((h, w, 4), dtype=np.uint8); a[:, :, :3] = 255
    y = np.linspace(0, 1, h)
    a[:, :, 3] = (np.clip(y ** 1.4, 0, 1) * 255).astype(np.uint8)[:, None]
    save(Image.fromarray(a, "RGBA"), "ui_grad_v.png")
    # soft radial glow
    S = 256
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    r = np.sqrt((xx - S / 2) ** 2 + (yy - S / 2) ** 2) / (S / 2)
    al = np.clip(1 - r, 0, 1) ** 2.2
    g = np.zeros((S, S, 4), dtype=np.uint8); g[:, :, :3] = 255; g[:, :, 3] = (al * 255).astype(np.uint8)
    save(Image.fromarray(g, "RGBA"), "ui_glow.png")
    # soft vignette
    al = np.clip((r - 0.52) / 0.62, 0, 1) ** 1.7
    v = np.zeros((S, S, 4), dtype=np.uint8); v[:, :, :3] = 8; v[:, :, 3] = (al * 190).astype(np.uint8)
    save(Image.fromarray(v, "RGBA"), "ui_vignette.png")
    # shadows
    sh = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle([48, 60, 208, 212], radius=40, fill=(8, 24, 20, 150))
    sh = sh.filter(ImageFilter.GaussianBlur(22))
    save(sh, "ui_shadow.png")
    # soft dot/paper texture overlay (very subtle, tileable)
    rng = np.random.default_rng(8)
    n = rng.normal(0, 1, (256, 256)).astype(np.float32)
    n = (np.clip(n * 0.5 + 0.5, 0, 1) * 60).astype(np.uint8)
    gr = np.zeros((256, 256, 4), dtype=np.uint8); gr[:, :, :3] = 255; gr[:, :, 3] = n
    save(Image.fromarray(gr, "RGBA"), "ui_paper.png")


def make_flat_shapes():
    # flat white circle, ring, diamond, pill, arrow chevron, small rounded squares for bars etc.
    S = 128; ss = 4
    def circ(name, fill=(255, 255, 255, 255), outline=None, width=0, inset=0):
        im = Image.new("RGBA", (S * ss, S * ss), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        box = [inset * ss, inset * ss, S * ss - 1 - inset * ss, S * ss - 1 - inset * ss]
        d.ellipse(box, fill=fill, outline=outline, width=width * ss)
        save(im.resize((S, S), Image.LANCZOS), name + ".png")
    circ("ui_circle")
    circ("ui_ring", fill=None, outline=(255, 255, 255, 255), width=10)
    circ("ui_ring_thin", fill=None, outline=(255, 255, 255, 255), width=4)
    circ("ui_ring_dashed", fill=None, outline=(255, 255, 255, 255), width=8)
    # rounded squares: tiny radius 10/16 for small elements, flat white
    for r in (8, 12, 16, 20):
        im = Image.new("RGBA", (128 * 4, 128 * 4), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        d.rounded_rectangle([0, 0, 128 * 4 - 1, 128 * 4 - 1], radius=r * 4, fill=(255, 255, 255, 255))
        save(im.resize((128, 128), Image.LANCZOS), f"ui_r{r}.png")
    # diamond
    im = Image.new("RGBA", (512, 512), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.polygon([(256, 24), (488, 256), (256, 488), (24, 256)], fill=(255, 255, 255, 255))
    save(im.resize((128, 128), Image.LANCZOS), "ui_diamond.png")
    # chevron / play / star-free shapes
    im = Image.new("RGBA", (512, 512), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.polygon([(176, 80), (384, 256), (176, 432), (176, 360), (272, 256), (176, 152)], fill=(255, 255, 255, 255))
    save(im.resize((96, 96), Image.LANCZOS), "ui_chevron.png")
    # spark / star (4-point)
    im = Image.new("RGBA", (512, 512), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    pts = []
    for i in range(8):
        a = -math.pi / 2 + i * math.pi / 4
        rr = 236 if i % 2 == 0 else 72
        pts.append((256 + rr * math.cos(a), 256 + rr * math.sin(a)))
    d.polygon(pts, fill=(255, 255, 255, 255))
    save(im.resize((96, 96), Image.LANCZOS), "ui_spark.png")


def make_emblem():
    # Crisp brand badge: deep forest disc, gold double ring, clean (unprinted) paddle + ball, CHOPPERS ribbon.
    size = 512; ss = 2; S = size * ss
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # drop shadow ring
    d.ellipse([14 * ss, 22 * ss, (size - 14) * ss, (size - 6) * ss], fill=(8, 26, 21, 180))
    # outer gold rim
    d.ellipse([16 * ss, 16 * ss, (size - 16) * ss - 1, (size - 16) * ss - 1], fill=hx("#D9A23E"))
    d.ellipse([16 * ss, 12 * ss, (size - 16) * ss - 1, (size - 20) * ss - 1], fill=hx("#F7D67B"))
    # dark outline + forest face
    d.ellipse([34 * ss, 34 * ss, (size - 34) * ss - 1, (size - 34) * ss - 1], fill=hx("#0E2F27"))
    d.ellipse([44 * ss, 44 * ss, (size - 44) * ss - 1, (size - 44) * ss - 1], fill=hx("#1D5445"))
    # inner subtle gradient overlay (top lighter arc)
    d.arc([70 * ss, 66 * ss, (size - 70) * ss, (size - 70) * ss], 200, 340, fill=(255, 255, 255, 46), width=18 * ss)
    # inner thin gold ring
    d.ellipse([74 * ss, 74 * ss, (size - 74) * ss - 1, (size - 74) * ss - 1], outline=hx("#E7BF6C"), width=5 * ss)
    # paddle graphic (clean, unprinted rubber — tilted -24°)
    paddle = Image.new("RGBA", (S, S), (0, 0, 0, 0)); pd = ImageDraw.Draw(paddle)
    cx, cy = 250 * ss, 232 * ss
    # blade oval: cream wood edge peeking around the red rubber sheet
    pd.ellipse([cx - 96 * ss, cy - 116 * ss, cx + 96 * ss, cy + 90 * ss], fill=hx("#F7EEDB"))
    pd.ellipse([cx - 86 * ss, cy - 106 * ss, cx + 82 * ss, cy + 78 * ss], fill=hx("#D9483B"))
    # soft satin sheen across the clean rubber (no text or marks)
    pd.arc([cx - 82 * ss, cy - 102 * ss, cx + 78 * ss, cy + 74 * ss], 200, 338, fill=(255, 255, 255, 64), width=12 * ss)
    pd.arc([cx - 62 * ss, cy - 78 * ss, cx + 44 * ss, cy + 6 * ss], 205, 320, fill=(255, 255, 255, 34), width=10 * ss)
    # handle (centered under blade, slight overlap)
    hw = 27 * ss; top = cy + 60 * ss; bot = cy + 204 * ss
    pd.rounded_rectangle([cx - hw, top, cx + hw, bot], radius=18 * ss, fill=hx("#8A562C"), outline=hx("#3F2410"), width=4 * ss)
    pd.rounded_rectangle([cx - hw + 8 * ss, top + 12 * ss, cx + hw - 8 * ss, bot - 14 * ss], radius=11 * ss, fill=hx("#A86C3A"))
    for k in range(4):
        y = top + 36 * ss + k * 26 * ss
        pd.line([(cx - hw + 12 * ss, y), (cx + hw - 12 * ss, y)], fill=hx("#6F4321"), width=4 * ss)
    pd.rounded_rectangle([cx - hw - 3 * ss, top - 9 * ss, cx + hw + 3 * ss, top + 12 * ss], radius=9 * ss, fill=hx("#E7BF6C"))
    paddle = paddle.rotate(-24, resample=Image.BICUBIC, center=(cx, cy))
    im = Image.alpha_composite(im, paddle)
    # ball with motion arc
    d = ImageDraw.Draw(im)
    bx, by, br = 356 * ss, 156 * ss, 29 * ss
    d.ellipse([bx - br - 5 * ss, by - br - 3 * ss, bx + br + 1 * ss, by + br + 8 * ss], fill=(8, 26, 21, 150))
    d.ellipse([bx - br, by - br, bx + br, by + br], fill=hx("#FAF6EA"))
    d.ellipse([bx - br + 6 * ss, by - br + 5 * ss, bx - 4 * ss, by - 5 * ss], fill=(255, 255, 255, 200))
    d.arc([bx + 34 * ss, by - 86 * ss, bx + 128 * ss, by + 12 * ss], 150, 260, fill=(247, 214, 123, 235), width=7 * ss)
    # ribbon base (sits above the disc bottom, under the paddle handle)
    rb = [96 * ss, 396 * ss, 416 * ss, 452 * ss]
    d.rounded_rectangle(rb, radius=28 * ss, fill=hx("#0E2F27"), outline=hx("#E7BF6C"), width=4 * ss)
    d.rounded_rectangle([108 * ss, 404 * ss, 404 * ss, 444 * ss], radius=20 * ss, outline=(231, 191, 108, 70), width=2 * ss)
    # letter-spaced CHOPPERS
    f2 = ImageFont.truetype(os.path.join(FONTS, "Fredoka-Bold.ttf"), 34 * ss)
    txt = "CHOPPERS"; sp = 5 * ss
    tw = sum(d.textbbox((0, 0), c, font=f2)[2] for c in txt) + sp * (len(txt) - 1)
    x = 256 * ss - tw / 2
    for c in txt:
        d.text((x, 425 * ss), c, font=f2, fill=hx("#F7EBD0"), anchor="lm")
        x += d.textbbox((0, 0), c, font=f2)[2] + sp
    # redraw the blade tip cleanly on top of the ribbon top edge? (handle passes over the ribbon, like the original)
    im = im.resize((size, size), Image.LANCZOS)
    save(im, "brand_emblem.png")


def make_app_icon():
    """1024 app icon: brand emblem on a soft sunlit-turf bokeh background (plus 512 + 192 UI copies)."""
    S = 1024
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    ty = yy / S
    # forest-teal vertical gradient (lighter sunlit top, deep green base)
    c_top = np.array(hx("#2E735F"), dtype=np.float32); c_mid = np.array(hx("#1C5645"), dtype=np.float32); c_bot = np.array(hx("#0F382C"), dtype=np.float32)
    t1 = np.clip(ty / 0.55, 0, 1)[..., None]; t2 = np.clip((ty - 0.55) / 0.45, 0, 1)[..., None]
    bg = np.where(ty[..., None] < 0.55, c_top * (1 - t1) + c_mid * t1, c_mid * (1 - t2) + c_bot * t2)
    # warm sunlit bokeh glow top-left + cool bounce top-right
    r1 = np.sqrt((xx - S * 0.18) ** 2 + (yy - S * 0.06) ** 2) / S
    bg += np.clip(1 - r1 * 1.55, 0, 1)[..., None] * np.array(hx("#7FB89A"), dtype=np.float32) * 0.55
    r2 = np.sqrt((xx - S * 0.94) ** 2 + (yy - S * 0.30) ** 2) / S
    bg += np.clip(1 - r2 * 1.9, 0, 1)[..., None] * np.array(hx("#4F9A86"), dtype=np.float32) * 0.45
    # large soft bokeh discs
    bokeh = np.zeros((S, S), dtype=np.float32)
    for (bx, by, br, ba) in [(160, 120, 210, 0.10), (850, 90, 240, 0.09), (640, 300, 150, 0.05), (250, 520, 180, 0.06), (930, 620, 200, 0.06)]:
        rr = np.sqrt((xx - bx) ** 2 + (yy - by) ** 2) / br
        bokeh += np.clip(1 - rr, 0, 1) ** 1.6 * ba
    bg += bokeh[..., None] * np.array([190, 235, 215], dtype=np.float32)
    # out-of-focus turf at the bottom (from the in-game court texture), matching the old icon's grass base
    turf_path = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Textures", "turf_court.png")
    if os.path.exists(turf_path):
        turf = Image.open(turf_path).convert("RGB").crop((0, 900, 2048, 1750)).resize((S, 400), Image.LANCZOS)
        turf = turf.filter(ImageFilter.GaussianBlur(1.1))
        tarr = np.asarray(turf, dtype=np.float32)
        tarr = tarr * np.array([0.62, 0.86, 0.72], dtype=np.float32)
        tarr = tarr * (0.72 + 0.22 * (np.linspace(0, 1, 400, dtype=np.float32)[:, None, None]))  # fade darker downward
        gy0 = S - 400
        gy = yy[gy0:, :]
        mask = np.clip((gy - (gy0 + 6)) / 150.0, 0, 1)[..., None] ** 1.2
        bg[gy0:, :, :] = bg[gy0:, :, :] * (1 - mask) + tarr * mask
    # gentle vignette
    vr = np.sqrt(((xx - S * 0.5) / (S * 0.62)) ** 2 + ((yy - S * 0.5) / (S * 0.62)) ** 2)
    bg *= (1.0 - 0.30 * np.clip(vr - 0.55, 0, 1) ** 1.5)[..., None]
    bg = np.clip(bg, 0, 255).astype(np.uint8)
    icon = Image.fromarray(bg, "RGB").convert("RGBA")
    emblem = Image.open(os.path.join(OUT, "brand_emblem.png")).convert("RGBA")
    E = 812
    emb = emblem.resize((E, E), Image.LANCZOS)
    # soft contact shadow behind the badge
    sh = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([106, 114, 106 + E, 114 + E], fill=(3, 14, 10, 130))
    sh = sh.filter(ImageFilter.GaussianBlur(16))
    icon = Image.alpha_composite(icon, sh)
    icon.alpha_composite(emb, ((S - E) // 2, (S - E) // 2 - 4))
    out = icon.convert("RGB")
    tex_dir = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Textures")
    out.save(os.path.join(tex_dir, "app_icon_1024.png"), "PNG")
    out.resize((512, 512), Image.LANCZOS).save(os.path.join(tex_dir, "app_icon_512.png"), "PNG")
    out.resize((192, 192), Image.LANCZOS).save(os.path.join(OUT, "app_icon_512.png"), "PNG")
    print("ICON app_icon_1024.png / app_icon_512.png")


def main():
    # chunky buttons
    make_chunky_button("ui_btn_gold", hx("#FFE88A"), hx("#FFD052"), hx("#F6B62E"), hx("#C68312"), hx("#5E3D0A"), hx("#FFF8D0"))
    make_chunky_button("ui_btn_green", hx("#52C583"), hx("#31A867"), hx("#258A53"), hx("#145A34"), hx("#0A3620"), hx("#B6F2CE"))
    make_chunky_button("ui_btn_forest", hx("#3B806C"), hx("#2A6555"), hx("#1F5042"), hx("#0F2E26"), hx("#071B16"), hx("#8DD1BD"))
    make_chunky_button("ui_btn_teal", hx("#43C7C0"), hx("#24A6A2"), hx("#188785"), hx("#0D5A5B"), hx("#063837"), hx("#B2EFEB"))
    make_chunky_button("ui_btn_coral", hx("#FFAA8E"), hx("#F98267"), hx("#E6644B"), hx("#AA3D2C"), hx("#6D2318"), hx("#FFD8CD"))
    make_chunky_button("ui_btn_blue", hx("#6FBAF5"), hx("#4D9AE0"), hx("#3780C6"), hx("#205792"), hx("#12365D"), hx("#C9E7FF"))
    make_chunky_button("ui_btn_cream", hx("#FFFFFF"), hx("#FCF9F0"), hx("#F4EFE1"), hx("#D3C8AE"), hx("#A89878"), hx("#FFFFFF"))
    make_chunky_button("ui_btn_gray", hx("#B7BDBA"), hx("#9AA39F"), hx("#818C87"), hx("#5F6B66"), hx("#3F4A46"), hx("#E2E8E5"))

    # cards
    make_card("ui_card", hx("#FFFEFA"), hx("#F5F1E5"), hx("#CDBF9F"), hx("#D8CDB4"))
    make_card("ui_card_soft", hx("#F7F3E8"), hx("#EDE7D7"), hx("#D3C7AC"), hx("#D8CDB4"))
    make_card("ui_card_dark", hx("#2C6556"), hx("#173B32"), hx("#0B241E"), hx("#0A211B"))
    make_card("ui_card_dark_soft", hx("#245549"), hx("#15342C"), hx("#0B241E"), hx("#081C17"))

    # chips (96px, border 28)
    make_chip("ui_chip", hx("#FFFEFA"), hx("#F0EADB"), hx("#C5B696"))
    make_chip("ui_chip_dark", hx("#2C6556"), hx("#173B32"), hx("#0B241E"))
    make_chip("ui_chip_gold", hx("#FFE88A"), hx("#F7BD3A"), hx("#7B4E0C"))
    make_chip("ui_chip_green", hx("#E7F6EA"), hx("#CBEAD4"), hx("#4E9E6C"))
    make_chip("ui_chip_coral", hx("#FFE3DA"), hx("#F9C7B9"), hx("#B9543E"))
    make_chip("ui_chip_teal", hx("#DFF5F3"), hx("#BFE7E3"), hx("#3A908C"))
    make_chip("ui_chip_blue", hx("#E2F1FD"), hx("#C4E0F7"), hx("#3B7FBD"))

    make_outline("ui_outline", (255, 255, 255, 255), 26, 5)
    make_outline("ui_outline_thin", (255, 255, 255, 255), 24, 3)

    # orbs
    make_orb("ui_orb_gold", hx("#FFE88A"), hx("#FFD052"), hx("#F5B42C"), hx("#C68312"), hx("#6A450B"), hx("#FFF8D8"))
    make_orb("ui_orb_green", hx("#57C988"), hx("#33AA69"), hx("#258A53"), hx("#145A34"), hx("#0A3620"), hx("#C3F5D6"))
    make_orb("ui_orb_forest", hx("#3E8470"), hx("#2A6555"), hx("#1F5042"), hx("#0F2E26"), hx("#071B16"), hx("#9DDAC7"))
    make_orb("ui_orb_teal", hx("#48CBC4"), hx("#25A8A3"), hx("#188785"), hx("#0D5A5B"), hx("#063837"), hx("#B8F2EF"))
    make_orb("ui_orb_coral", hx("#FFAE93"), hx("#F98267"), hx("#E6644B"), hx("#AA3D2C"), hx("#6D2318"), hx("#FFDDD3"))
    make_orb("ui_orb_blue", hx("#74BEF7"), hx("#4D9AE0"), hx("#3780C6"), hx("#205792"), hx("#12365D"), hx("#D1EBFF"))
    make_orb("ui_orb_cream", hx("#FFFFFF"), hx("#FBF7EC"), hx("#EFE8D8"), hx("#D0C4AA"), hx("#A09070"), hx("#FFFFFF"))

    make_bars()
    make_gradients()
    make_flat_shapes()
    make_emblem()
    make_app_icon()
    print("UI NATURAL SPRITES DONE")


if __name__ == "__main__":
    main()
