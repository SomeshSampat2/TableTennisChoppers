"""v2 environment textures: soft/rock terrain detail, lush mown turf, birch bark, sail cloth, foam ring.
Run: python3 env_textures_v2.py   (outputs into Assets/TableTennisHigh/Resources/Textures)
"""
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance, ImageOps

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "ArtSource", "downloads", "polyhaven")
OUT = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Textures")


def save(im, name, quality=None):
    path = os.path.join(OUT, name)
    if name.lower().endswith((".jpg", ".jpeg")):
        im.convert("RGB").save(path, "JPEG", quality=quality or 92, subsampling=0)
    else:
        im.save(path)
    print("TEX", name, im.size)


def periodic_noise(h, w, cells, rng):
    """Tileable smooth value noise: random grid of cells x cells upsampled with wrap."""
    g = rng.random((cells, cells)).astype(np.float32)
    g3 = np.tile(g, (3, 3))
    im = Image.fromarray((g3 * 255).astype(np.uint8)).resize((w * 3, h * 3), Image.BICUBIC)
    arr = np.asarray(im, dtype=np.float32) / 255.0
    return arr[h:2 * h, w:2 * w]


def periodic_fbm(h, w, base_cells=4, octaves=6, seed=1, gain=0.55):
    rng = np.random.default_rng(seed)
    out = np.zeros((h, w), dtype=np.float32); amp = 1.0; norm = 0.0; c = base_cells
    for o in range(octaves):
        out += periodic_noise(h, w, c, rng) * amp; norm += amp; amp *= gain; c = min(c * 2, min(h, w) // 4)
    out /= norm
    return (out - out.min()) / (out.max() - out.min() + 1e-6)


def norm01(a):
    if isinstance(a, Image.Image):
        a = np.asarray(a, dtype=np.float32) / 255.0
    a = a.astype(np.float32)
    return (a - a.min()) / (a.max() - a.min() + 1e-6)


def make_detail_soft():
    S = 1024
    h, w = S, S
    n1 = periodic_fbm(h, w, 3, 6, seed=11, gain=0.58)
    n2 = periodic_fbm(h, w, 8, 4, seed=12, gain=0.6)
    # fine directional blades / grain streaks (wrap-safe via tiling sine sum)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    rng = np.random.default_rng(13)
    streak = np.zeros((h, w), dtype=np.float32)
    for k in range(26):
        fx = rng.integers(0, 14) * (1 if rng.random() < 0.5 else -1)
        fy = rng.integers(6, 26)
        ph = rng.random() * math.tau
        streak += np.sin((xx * fx + yy * fy) / w * math.tau + ph) * rng.uniform(0.3, 1.0)
    streak = streak / 26.0
    v = 0.55 + (n1 - 0.5) * 0.42 + (n2 - 0.5) * 0.24 + streak * 0.10
    v = np.clip(v, 0, 1)
    # slight warm/cool chroma grain
    chroma = (periodic_fbm(h, w, 6, 3, seed=15) - 0.5) * 0.08
    rgb = np.stack([v * (1 + chroma), v, v * (0.94 - chroma * 0.6)], axis=-1)
    save(Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), "RGB"), "detail_soft.jpg", 90)


def make_detail_rock():
    S = 1024
    src = np.asarray(Image.open(os.path.join(SRC, "rock_face_03_Diffuse.jpg")).convert("L").resize((S, S), Image.LANCZOS), dtype=np.float32) / 255.0
    im = ImageEnhance.Contrast(Image.fromarray((src * 255).astype(np.uint8))).enhance(1.25).filter(ImageFilter.GaussianBlur(0.6))
    src = np.asarray(im, dtype=np.float32) / 255.0
    src = norm01(src)
    # cracks: ridged noise
    r = periodic_fbm(S, S, 5, 5, seed=21, gain=0.6)
    cracks = np.abs(r * 2 - 1) ** 0.55
    v = 0.50 + (src - 0.5) * 0.62 + (cracks - 0.6) * 0.20
    v = np.clip(v, 0, 1)
    ch = (periodic_fbm(S, S, 4, 3, seed=22) - 0.5) * 0.07
    rgb = np.stack([v * (1 + ch), v * (0.985 + ch * 0.3), v * (0.94 - ch * 0.5)], axis=-1)
    save(Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), "RGB"), "detail_rock.jpg", 90)


def colorize_grass(src_img, target_dark, target_light, sat=1.05, contrast=1.16, brightness=0.96, mix=0.72):
    im = ImageEnhance.Contrast(src_img.convert("RGB")).enhance(contrast)
    im = ImageEnhance.Brightness(im).enhance(brightness)
    lum = np.asarray(im.convert("L"), dtype=np.float32) / 255.0
    lum = norm01(lum ** 0.85)
    orig = np.asarray(ImageEnhance.Color(src_img.convert("RGB")).enhance(sat), dtype=np.float32) / 255.0
    d = (np.array(target_dark, dtype=np.float32) / 255.0)[None, None, :]
    l = (np.array(target_light, dtype=np.float32) / 255.0)[None, None, :]
    mapped = d + (l - d) * lum[..., None]
    out = mapped * mix + orig * (1.0 - mix) * np.array([0.72, 1.0, 0.58], dtype=np.float32)[None, None, :] * 1.18
    return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), "RGB")


def hx(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def make_turf():
    S = 2048
    src = Image.open(os.path.join(SRC, "leafy_grass_Diffuse.jpg")).resize((S, S), Image.LANCZOS)
    # natural, rich English lawn: deep green with a touch of olive warmth (not neon)
    base = colorize_grass(src, hx("#1E3718"), hx("#5C8A39"), sat=0.95, contrast=1.20, brightness=0.96, mix=0.66)
    arr = np.asarray(base, dtype=np.float32) / 255.0
    H = W = S
    x = np.arange(W, dtype=np.float32)
    # 8 crisp-but-soft mowing stripes across U
    phase = (x / W * 8.0)
    stripe = 0.5 + 0.5 * np.tanh(np.sin(phase * math.tau) * 2.4)
    stripe = (0.952 + 0.096 * stripe).astype(np.float32)
    f = periodic_fbm(H, W, 3, 4, seed=31, gain=0.55)
    var = 0.93 + 0.14 * f
    # very subtle warm dry patches
    dry = periodic_fbm(H, W, 5, 4, seed=33)
    arr *= (stripe[None, :, None] * var[..., None])
    warm = np.array([1.06, 1.02, 0.86], dtype=np.float32)[None, None, :]
    arr = arr * (1 + (warm - 1) * np.clip((dry - 0.55) * 2.2, 0, 0.5)[..., None])
    save(Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), "RGB"), "turf_court.png")


def make_birch_bark():
    W, H = 1024, 1024
    rng = np.random.default_rng(41)
    base = np.ones((H, W, 3), dtype=np.float32) * np.array([0.90, 0.885, 0.845], dtype=np.float32)
    # gentle vertical shading + horizontal lenticels (dark dashes) wrapping horizontally
    im = Image.fromarray((base * 255).astype(np.uint8)).convert("L")
    d = ImageDraw.Draw(im)
    rows = 46
    for r in range(rows):
        y = int((r + 0.5) * H / rows + rng.uniform(-8, 8))
        n_dash = rng.integers(3, 8)
        for k in range(n_dash):
            x = rng.uniform(0, W)
            ln = rng.uniform(40, 190)
            th = rng.uniform(3, 12)
            col = int(rng.uniform(20, 80))
            # wrap-around draw
            for ox in (-W, 0, W):
                d.rounded_rectangle([x + ox, y - th * 0.5, x + ox + ln, y + th * 0.5], radius=th * 0.45, fill=col)
    # larger dark scars
    for k in range(10):
        x = rng.uniform(0, W); y = rng.uniform(0, H); ln = rng.uniform(70, 180); th = rng.uniform(18, 42)
        d.polygon([(x, y), (x + ln * 0.5, y - th * 0.5), (x + ln, y - th * 0.1), (x + ln * 0.6, y + th * 0.45), (x + ln * 0.1, y + th * 0.35)], fill=int(rng.uniform(28, 60)))
    lum = np.asarray(im, dtype=np.float32) / 255.0
    # papery horizontal wrinkles
    wr = periodic_fbm(H, W, 4, 4, seed=43)
    xx = np.arange(W, dtype=np.float32)[None, :]
    yy = np.arange(H, dtype=np.float32)[:, None]
    fine = 0.02 * np.sin(yy * 0.9 + np.sin(xx * 0.012) * 4.0) + (wr - 0.5) * 0.12
    v = np.clip(lum * (0.97 + fine), 0, 1)
    # warm cream tint with cool shadow
    rgb = np.stack([v * 1.0, v * 0.975, v * 0.92], axis=-1)
    dark = np.stack([v * 0.82, v * 0.78, v * 0.70], axis=-1)
    k = np.clip((v - 0.45) * 4, 0, 1)[..., None]
    rgb = dark * (1 - k) + rgb * k
    save(Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), "RGB"), "bark_birch.jpg", 92)


def make_sail_cloth():
    S = 512
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    base = 0.955 + 0.03 * np.sin(xx * 0.05) * 0.3
    # panel seams (vertical) + stitch lines
    seams = np.zeros((S, S), dtype=np.float32)
    for cx in (S * 0.25, S * 0.5, S * 0.75):
        seams += np.exp(-((xx - cx) / 2.2) ** 2)
    rng = np.random.default_rng(51)
    dbl = np.stack([base, base * 0.985, base * 0.94], axis=-1)
    dbl -= np.clip(seams, 0, 1)[..., None] * np.array([0.09, 0.09, 0.085], dtype=np.float32)
    # faint cross stitches
    stitch = ((yy % 14) < 2).astype(np.float32) * np.clip(seams * 3, 0, 1) * 0.06
    dbl -= stitch[..., None]
    # fabric weave noise
    n = periodic_fbm(S, S, 4, 3, seed=53)[..., None] - 0.5
    dbl += n * 0.05
    save(Image.fromarray((np.clip(dbl, 0, 1) * 255).astype(np.uint8), "RGB"), "sail_cloth.jpg", 92)


def make_foam_ring():
    S = 512
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    cx = cy = (S - 1) / 2.0
    dx = (xx - cx) / (S * 0.5); dy = (yy - cy) / (S * 0.5)
    r = np.sqrt(dx * dx + dy * dy)
    ang = np.arctan2(dy, dx)
    n = periodic_fbm(S, S, 6, 4, seed=61)
    n2 = periodic_fbm(S, S, 12, 3, seed=62)
    wob = 0.06 * np.sin(ang * 7.0 + n * 5.0) + 0.035 * np.sin(ang * 13.0 + 2.0)
    ring = np.exp(-((r + wob - 0.74 + (n - 0.5) * 0.16) / 0.055) ** 2)
    ring2 = np.exp(-((r + wob * 0.6 - 0.60 + (n2 - 0.5) * 0.12) / 0.035) ** 2) * 0.55
    inner = np.clip((r - 0.35) / 0.22, 0, 1) * np.clip((0.86 - r) / 0.12, 0, 1) * (n2 > 0.55) * 0.42 * np.clip((n2 - 0.55) * 6, 0, 1)
    a = np.clip(ring + ring2 + inner, 0, 1)
    a *= np.clip((0.93 - r) / 0.08, 0, 1)
    rgba = np.zeros((S, S, 4), dtype=np.uint8)
    rgba[..., :3] = 255
    rgba[..., 3] = (a * 255).astype(np.uint8)
    save(Image.fromarray(rgba, "RGBA"), "foam_ring.png")


if __name__ == "__main__":
    make_detail_soft()
    make_detail_rock()
    make_turf()
    make_birch_bark()
    make_sail_cloth()
    make_foam_ring()
    print("ENV TEXTURES V2 DONE")
