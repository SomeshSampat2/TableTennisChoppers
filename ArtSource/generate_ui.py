"""UI sprite atlas generator: rounded 9-slice shapes, glows, gradients, flags."""
import os
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Sprites", "UI")
os.makedirs(OUT, exist_ok=True)


def save(img, name):
    img.save(os.path.join(OUT, name), "PNG")
    print("UI", name, img.size)


def rounded(size, radius, fill=(255, 255, 255, 255), stroke=0, stroke_col=(255, 255, 255, 255), aa=4):
    S = size * aa
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    r = radius * aa
    if fill is not None:
        d.rounded_rectangle([0, 0, S - 1, S - 1], radius=r, fill=fill)
    if stroke > 0:
        sw = stroke * aa
        d.rounded_rectangle([sw // 2, sw // 2, S - 1 - sw // 2, S - 1 - sw // 2], radius=max(0, r - sw // 2), outline=stroke_col, width=sw)
    return im.resize((size, size), Image.LANCZOS)


def gen_shapes():
    for r in (10, 16, 24, 34, 48):
        save(rounded(128, r), f"ui_r{r}.png")
        save(rounded(128, r, fill=None, stroke=4), f"ui_stroke_r{r}.png")
    # pill 160x72
    save(rounded(128, 48), "ui_pill.png")  # sliced with border 48
    # circles
    S = 128
    im = Image.new("RGBA", (S * 4, S * 4), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([0, 0, S * 4 - 1, S * 4 - 1], fill=(255, 255, 255, 255))
    save(im.resize((S, S), Image.LANCZOS), "ui_circle.png")
    im = Image.new("RGBA", (S * 4, S * 4), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([10, 10, S * 4 - 11, S * 4 - 11], outline=(255, 255, 255, 255), width=44)
    save(im.resize((S, S), Image.LANCZOS), "ui_ring.png")
    im = Image.new("RGBA", (S * 4, S * 4), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([6, 6, S * 4 - 7, S * 4 - 7], outline=(255, 255, 255, 255), width=18)
    save(im.resize((S, S), Image.LANCZOS), "ui_ring_thin.png")
    # soft shadow rounded card
    sh = Image.new("RGBA", (256, 256), (0, 0, 0, 0)); d = ImageDraw.Draw(sh)
    d.rounded_rectangle([56, 64, 200, 208], radius=32, fill=(0, 0, 0, 190))
    sh = sh.filter(ImageFilter.GaussianBlur(18))
    save(sh, "ui_shadow.png")
    # gradients
    w, h = 256, 8
    a = np.zeros((h, w, 4), dtype=np.uint8); a[:, :, :3] = 255; a[:, :, 3] = np.linspace(0, 255, w)[None, :]
    save(Image.fromarray(a, "RGBA"), "ui_grad_h.png")
    a = np.zeros((w, h, 4), dtype=np.uint8); a[:, :, :3] = 255; a[:, :, 3] = np.linspace(255, 0, w)[:, None]
    save(Image.fromarray(a, "RGBA"), "ui_grad_v.png")
    # radial glow
    S = 256
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    r = np.sqrt((xx - S / 2) ** 2 + (yy - S / 2) ** 2) / (S / 2)
    al = np.clip(1 - r, 0, 1) ** 2.2
    g = np.zeros((S, S, 4), dtype=np.uint8); g[:, :, :3] = 255; g[:, :, 3] = (al * 255).astype(np.uint8)
    save(Image.fromarray(g, "RGBA"), "ui_glow.png")
    # vignette (transparent center, dark edges)
    al = np.clip((r - 0.45) / 0.75, 0, 1) ** 1.8
    v = np.zeros((S, S, 4), dtype=np.uint8); v[:, :, :3] = 0; v[:, :, 3] = (al * 230).astype(np.uint8)
    save(Image.fromarray(v, "RGBA"), "ui_vignette.png")
    # directional shade: bottom-heavy gradient for cards
    a = np.zeros((S, 8, 4), dtype=np.uint8); a[:, :, :3] = 0; a[:, :, 3] = (np.linspace(0, 1, S) ** 1.4 * 200).astype(np.uint8)[:, None]
    save(Image.fromarray(a, "RGBA"), "ui_shade_v.png")
    # diamond + chevron
    S = 128
    im = Image.new("RGBA", (S * 4, S * 4), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.polygon([(S * 2, 16), (S * 4 - 16, S * 2), (S * 2, S * 4 - 16), (16, S * 2)], fill=(255, 255, 255, 255))
    save(im.resize((S, S), Image.LANCZOS), "ui_diamond.png")
    # stripe / speed slash
    im = Image.new("RGBA", (64, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.polygon([(26, 0), (48, 0), (22, 64), (0, 64)], fill=(255, 255, 255, 255))
    save(im, "ui_slash.png")
    # fine grain overlay
    rng = np.random.default_rng(3)
    n = rng.integers(0, 255, (256, 256, 1), dtype=np.uint8)
    gr = np.zeros((256, 256, 4), dtype=np.uint8); gr[:, :, :3] = n; gr[:, :, 3] = 14
    save(Image.fromarray(gr, "RGBA"), "ui_grain.png")
    # half-arc gauge sprite (270 degrees) for charge meters
    S = 512
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.arc([24, 24, S - 25, S - 25], start=135, end=405, fill=(255, 255, 255, 255), width=34)
    save(im.resize((256, 256), Image.LANCZOS), "ui_arc.png")


def round_corners(im, radius):
    w, h = im.size
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=255)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.paste(im, (0, 0), mask)
    return out


def star(d, cx, cy, r, col, rot=-math.pi / 2, inner=0.42):
    pts = []
    for i in range(10):
        a = rot + i * math.pi / 5
        rr = r if i % 2 == 0 else r * inner
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    d.polygon(pts, fill=col)


def gen_flags():
    W, H = 168, 112
    flags = {}

    def base(col):
        return Image.new("RGB", (W, H), col)

    # JPN
    im = base((250, 250, 250)); d = ImageDraw.Draw(im); d.ellipse([W // 2 - 32, H // 2 - 32, W // 2 + 32, H // 2 + 32], fill=(200, 30, 45)); flags["flag_jpn.png"] = im
    # BRA
    im = base((20, 150, 70)); d = ImageDraw.Draw(im); d.polygon([(W // 2, 14), (W - 22, H // 2), (W // 2, H - 14), (22, H // 2)], fill=(250, 205, 40)); d.ellipse([W // 2 - 26, H // 2 - 26, W // 2 + 26, H // 2 + 26], fill=(30, 60, 160))
    d.arc([W // 2 - 30, H // 2 - 4, W // 2 + 46, H // 2 + 36], 200, 280, fill=(245, 245, 245), width=4); flags["flag_bra.png"] = im
    # SWE
    im = base((0, 106, 167)); d = ImageDraw.Draw(im); d.rectangle([0, H // 2 - 15, W, H // 2 + 15], fill=(254, 204, 2)); d.rectangle([W // 3 - 15, 0, W // 3 + 15, H], fill=(254, 204, 2)); flags["flag_swe.png"] = im
    # CHN
    im = base((222, 41, 16)); d = ImageDraw.Draw(im); star(d, 36, 34, 20, (255, 222, 0))
    for (x, y) in [(66, 20), (78, 36), (78, 54), (66, 68)]:
        star(d, x, y, 7, (255, 222, 0)); flags["flag_chn.png"] = im
    # GER
    im = base((0, 0, 0)); d = ImageDraw.Draw(im); d.rectangle([0, H // 3, W, 2 * H // 3], fill=(221, 0, 0)); d.rectangle([0, 2 * H // 3, W, H], fill=(255, 206, 0)); flags["flag_ger.png"] = im
    # FRA
    im = base((255, 255, 255)); d = ImageDraw.Draw(im); d.rectangle([0, 0, W // 3, H], fill=(0, 35, 149)); d.rectangle([2 * W // 3, 0, W, H], fill=(238, 42, 58)); flags["flag_fra.png"] = im
    # KOR
    im = base((250, 250, 250)); d = ImageDraw.Draw(im); d.pieslice([W // 2 - 30, H // 2 - 30, W // 2 + 30, H // 2 + 30], 180, 360, fill=(205, 46, 58)); d.pieslice([W // 2 - 30, H // 2 - 30, W // 2 + 30, H // 2 + 30], 0, 180, fill=(0, 71, 160))
    d.ellipse([W // 2 - 30, H // 2 - 30, W // 2 + 30, H // 2 + 30], outline=(250, 250, 250), width=0)
    d.pieslice([W // 2 - 15, H // 2 - 30, W // 2 + 15, H // 2], 0, 180, fill=(205, 46, 58)); d.pieslice([W // 2 - 15, H // 2, W // 2 + 15, H // 2 + 30], 180, 360, fill=(0, 71, 160))
    for (cx, cy) in [(36, 32), (132, 32), (36, 80), (132, 80)]:
        for k in (-1, 0, 1):
            d.line([(cx - 16, cy + k * 7), (cx + 16, cy + k * 7 + 4)], fill=(20, 20, 20), width=4)
    flags["flag_kor.png"] = im
    # USA
    im = base((255, 255, 255)); d = ImageDraw.Draw(im)
    for i in range(13):
        if i % 2 == 0:
            d.rectangle([0, i * H / 13, W, (i + 1) * H / 13], fill=(178, 34, 52))
    d.rectangle([0, 0, W * 0.42, H * 7 / 13], fill=(60, 59, 110))
    for r in range(4):
        for c in range(5):
            d.ellipse([8 + c * 13, 8 + r * 13, 12 + c * 13, 12 + r * 13], fill=(255, 255, 255))
    flags["flag_usa.png"] = im
    # NGR
    im = base((255, 255, 255)); d = ImageDraw.Draw(im); d.rectangle([0, 0, W // 3, H], fill=(0, 135, 81)); d.rectangle([2 * W // 3, 0, W, H], fill=(0, 135, 81)); flags["flag_ngr.png"] = im
    # IND
    im = base((255, 255, 255)); d = ImageDraw.Draw(im); d.rectangle([0, 0, W, H // 3], fill=(255, 153, 51)); d.rectangle([0, 2 * H // 3, W, H], fill=(19, 136, 8))
    d.ellipse([W // 2 - 17, H // 2 - 17, W // 2 + 17, H // 2 + 17], outline=(0, 0, 128), width=4); d.ellipse([W // 2 - 4, H // 2 - 4, W // 2 + 4, H // 2 + 4], fill=(0, 0, 128)); flags["flag_ind.png"] = im
    # ESP
    im = base((170, 21, 27)); d = ImageDraw.Draw(im); d.rectangle([0, H // 4, W, 3 * H // 4], fill=(241, 191, 0)); flags["flag_esp.png"] = im
    im = base((198, 54, 60)); d = ImageDraw.Draw(im); d.rectangle([0, H // 3, W, 2 * H // 3], fill=(20, 52, 130)); d.rectangle([0, 2 * H // 3, W, H], fill=(250, 250, 250)); d.ellipse([W // 6 - 22, H // 2 - 22, W // 6 + 22, H // 2 + 22], fill=(240, 200, 80)); flags["flag_srb.png"] = im

    for name, im in flags.items():
        out = round_corners(im, 18).resize((W * 2, H * 2), Image.LANCZOS)
        save(out, name)


if __name__ == "__main__":
    gen_shapes()
    gen_flags()
    print("UI SPRITES DONE")
