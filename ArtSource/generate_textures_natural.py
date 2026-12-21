"""Natural-theme texture pipeline for Table Tennis Choppers.

Outputs crisp, high-resolution PBR albedo + normal maps built from CC0 Poly Haven
sources (see ArtSource/downloads/polyhaven) plus procedural table, net, paddle,
ball and foliage textures. Re-run:  python3 generate_textures_natural.py
Optional section args: skies ground pbr table net apron paddles ball foliage sign
"""
import os
import math
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance, ImageOps

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "ArtSource", "downloads", "polyhaven")
FONTS = os.path.join(ROOT, "ArtSource", "downloads", "fonts")
OUT = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Textures")
os.makedirs(OUT, exist_ok=True)

rng = np.random.default_rng(20261220)
random.seed(20261220)


def F(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), size)


def save_rgb(im, name, quality=None):
    path = os.path.join(OUT, name)
    if name.lower().endswith((".jpg", ".jpeg")) and quality:
        im.convert("RGB").save(path, "JPEG", quality=quality, subsampling=0)
    else:
        im.save(path)
    print("TEX", name, im.size)


def norm01(a):
    mn, mx = float(a.min()), float(a.max())
    return (a - mn) / max(1e-6, mx - mn)


def fbm(h, w, scales=(8, 16, 32, 64), weights=(0.45, 0.28, 0.17, 0.10), seed=0):
    """Cheap smooth fractal noise in [0,1] using bilinear upsampled random grids."""
    r = np.random.default_rng(seed)
    out = np.zeros((h, w), dtype=np.float32)
    for sc, wt in zip(scales, weights):
        gh, gw = max(2, h // sc), max(2, w // sc)
        g = r.random((gh, gw), dtype=np.float32)
        g = np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), dtype=np.float32) / 255.0
        out += g * wt
    return norm01(out)


def normal_from_height(height, strength=2.0):
    """height float array -> OpenGL normal map RGB image."""
    gy, gx = np.gradient(height.astype(np.float32))
    nx = -gx * strength
    ny = gy * strength  # GL: +Y up (image origin top-left so flip)
    nz = np.ones_like(height, dtype=np.float32)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx, ny, nz = nx / ln, ny / ln, nz / ln
    arr = np.stack([(nx * 0.5 + 0.5), (ny * 0.5 + 0.5), (nz * 0.5 + 0.5)], axis=-1)
    return Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), "RGB")


def load_src(name):
    return Image.open(os.path.join(SRC, name))


def hexrgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def tint_scale(im, scale_rgb, sat=1.0, bright=1.0, contrast=1.0):
    im = ImageEnhance.Color(im.convert("RGB")).enhance(sat)
    im = ImageEnhance.Brightness(im).enhance(bright)
    im = ImageEnhance.Contrast(im).enhance(contrast)
    a = np.asarray(im, dtype=np.float32) / 255.0
    a *= np.array(scale_rgb, dtype=np.float32)[None, None, :]
    return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), "RGB")


def colorize_grass(src_img, target_dark, target_light, sat=1.15, contrast=1.18, brightness=1.0):
    """Map luminance detail of grass photo onto a rich natural palette."""
    im = ImageEnhance.Contrast(src_img.convert("RGB")).enhance(contrast)
    im = ImageEnhance.Brightness(im).enhance(brightness)
    lum = np.asarray(im.convert("L"), dtype=np.float32) / 255.0
    lum = norm01(lum ** 0.85)
    # keep some original hue variation (dry blades / clover)
    orig = np.asarray(ImageEnhance.Color(src_img.convert("RGB")).enhance(sat), dtype=np.float32) / 255.0
    d = (np.array(target_dark, dtype=np.float32) / 255.0)[None, None, :]
    l = (np.array(target_light, dtype=np.float32) / 255.0)[None, None, :]
    mapped = d + (l - d) * lum[..., None]
    mix = 0.72
    out = mapped * mix + orig * (1.0 - mix) * np.array([0.72, 1.0, 0.58], dtype=np.float32)[None, None, :] * 1.18
    return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), "RGB")


# ======================================================================
# 1. Skyboxes & PBR base textures from Poly Haven
# ======================================================================
def copy_skies():
    for slug, name in [("kloofendal_48d_partly_cloudy_puresky", "sky_meadow.hdr"), ("table_mountain_2_puresky", "sky_coast.hdr"), ("kloppenheim_05_puresky", "sky_alpine.hdr")]:
        data = open(os.path.join(SRC, f"hdri_{slug}_4k.hdr"), "rb").read()
        open(os.path.join(OUT, name), "wb").write(data)
        print("SKY", name, len(data) // 1024, "KB")


def make_ground_textures():
    # Lush natural grass ground (tiling)
    src = load_src("leafy_grass_Diffuse.jpg").resize((2048, 2048), Image.LANCZOS)
    rich = colorize_grass(src, hexrgb("#1A3114"), hexrgb("#648F3A"), sat=1.05, contrast=1.16, brightness=0.96)
    save_rgb(rich, "ground_grass.png")
    # Second, drier / finer turf for links
    src2 = load_src("grass_ground_Diffuse.jpg").resize((2048, 2048), Image.LANCZOS)
    links = colorize_grass(src2, hexrgb("#2A3B1A"), hexrgb("#7A8C44"), sat=0.9, contrast=1.12, brightness=0.96)
    save_rgb(links, "ground_links.png")
    # Normals (GL -> Unity)
    for src_name, out_name in [("leafy_grass_nor_gl.jpg", "ground_grass_normal.jpg"), ("grass_ground_nor_gl.jpg", "ground_links_normal.jpg")]:
        n = load_src(src_name).resize((2048, 2048), Image.LANCZOS)
        save_rgb(n, out_name, quality=94)

    # Court turf: rich mown emerald with subtle mowing stripes and fine grain
    base = rich.resize((2048, 2048), Image.LANCZOS)
    arr = np.asarray(base, dtype=np.float32) / 255.0
    arr = np.clip(arr * np.array([0.88, 1.00, 0.82], dtype=np.float32)[None, None, :], 0, 1)
    # broad stripe bands across U (8 stripes)
    H, W = 2048, 2048
    x = np.arange(W, dtype=np.float32)
    stripe = np.where(((x // (W / 8)).astype(int) % 2) == 0, 1.045, 0.935).astype(np.float32)
    # soften stripe transitions slightly
    k = 7
    stripe = np.convolve(np.pad(stripe, (k // 2, k // 2), mode="edge"), np.ones(k) / k, mode="valid").astype(np.float32)
    # add gentle central light falloff and big-scale variation
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    f = fbm(H, W, scales=(128, 64, 32), weights=(0.5, 0.3, 0.2), seed=11)
    var = 0.93 + 0.14 * f
    arr *= (stripe[None, :, None] * var[..., None])
    # slight warm sunlit highlights
    arr = np.clip(arr * 1.0, 0, 1)
    save_rgb(Image.fromarray((arr * 255).astype(np.uint8), "RGB"), "turf_court.png")
    n = load_src("leafy_grass_nor_gl.jpg").resize((2048, 2048), Image.LANCZOS)
    save_rgb(n, "turf_court_normal.jpg", quality=94)


def make_pbr_sources():
    # oak veneer - pale blade wood
    oak = load_src("oak_veneer_01_Diffuse.jpg").resize((1024, 1024), Image.LANCZOS)
    blade = tint_scale(oak, (1.08, 0.98, 0.82), sat=0.82, bright=1.12, contrast=1.06)
    save_rgb(blade, "wood_blade.png")
    bn = load_src("oak_veneer_01_nor_gl.jpg").resize((1024, 1024), Image.LANCZOS)
    save_rgb(bn, "wood_blade_normal.jpg", quality=94)

    # handle wood - richer, warmer walnut-stained grain with subtle grip bands
    handle = tint_scale(oak, (0.72, 0.47, 0.27), sat=1.15, bright=0.95, contrast=1.18)
    arr = np.asarray(handle, dtype=np.float32) / 255.0
    yy = np.arange(1024, dtype=np.float32)[:, None]
    # fine transverse grip ribs (handle V axis = length)
    ribs = 1.0 - 0.075 * (np.sin(yy / 1024.0 * math.pi * 2 * 26.0) * 0.5 + 0.5) ** 1.5
    arr = np.clip(arr * ribs[..., None], 0, 1)
    # subtle dark edge vignette
    xx = np.arange(1024, dtype=np.float32)[None, :] / 1024.0
    edge = 0.86 + 0.14 * np.sin(np.clip(xx, 0, 1) * math.pi)
    arr *= edge[..., None]
    save_rgb(Image.fromarray((arr * 255).astype(np.uint8), "RGB"), "wood_handle.png")
    save_rgb(load_src("oak_veneer_01_nor_gl.jpg").resize((1024, 1024), Image.LANCZOS), "wood_handle_normal.jpg", quality=94)

    # Natural outdoor timber (benches, pavilion) - warm honey/teak
    wt = load_src("wood_table_001_Diffuse.jpg").resize((1024, 1024), Image.LANCZOS)
    nat = tint_scale(wt, (1.35, 1.05, 0.72), sat=0.78, bright=1.5, contrast=1.08)
    save_rgb(nat, "wood_natural.jpg", quality=92)
    save_rgb(load_src("wood_table_001_nor_gl.jpg").resize((1024, 1024), Image.LANCZOS), "wood_natural_normal.jpg", quality=92)

    # canvas / linen - off-white for net tape and parasols
    lin = load_src("rough_linen_Diffuse.jpg").resize((1024, 1024), Image.LANCZOS)
    lin = tint_scale(lin, (1.06, 1.0, 0.9), sat=0.3, bright=1.18, contrast=1.02)
    save_rgb(lin, "canvas_linen.jpg", quality=92)
    save_rgb(load_src("rough_linen_nor_gl.jpg").resize((1024, 1024), Image.LANCZOS), "canvas_linen_normal.jpg", quality=92)

    # Bark
    save_rgb(load_src("bark_brown_02_Diffuse.jpg").resize((1024, 1024), Image.LANCZOS), "bark_oak.jpg", quality=90)
    save_rgb(load_src("bark_brown_02_nor_gl.jpg").resize((1024, 1024), Image.LANCZOS), "bark_oak_normal.jpg", quality=90)
    save_rgb(load_src("pine_bark_Diffuse.jpg").resize((1024, 1024), Image.LANCZOS), "bark_pine.jpg", quality=90)
    save_rgb(load_src("pine_bark_nor_gl.jpg").resize((1024, 1024), Image.LANCZOS), "bark_pine_normal.jpg", quality=90)

    # Rock
    save_rgb(load_src("rock_face_03_Diffuse.jpg").resize((1024, 1024), Image.LANCZOS), "rock_diffuse.jpg", quality=88)
    save_rgb(load_src("rock_face_03_nor_gl.jpg").resize((1024, 1024), Image.LANCZOS), "rock_normal.jpg", quality=88)


def make_table_top():
    """2048 x 4096 official-proportion table surface with crisp lines + subtle branding."""
    W, H = 2048, 4096
    # base blue with natural paper/micro variation (deep championship blue)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    base_rgb = np.array(hexrgb("#0C4C7E"), dtype=np.float32) / 255.0
    n1 = fbm(H, W, scales=(256, 128, 64, 16), weights=(0.35, 0.3, 0.22, 0.13), seed=41)
    n2 = fbm(H, W, scales=(8, 4), weights=(0.6, 0.4), seed=42)
    grain = (n2 - 0.5) * 0.055
    # gentle directional lighting across surface (subtle, mostly lighting handles it)
    sweep = 0.035 * np.sin(xx / W * math.pi * 2.0 + 0.4) + 0.03 * np.cos(yy / H * math.pi * 2.0)
    # fine brushed micro streaks along length
    streak = np.random.default_rng(7).normal(0, 0.018, (H, W // 16 + 1)).astype(np.float32)
    streak = np.asarray(Image.fromarray(streak).resize((W, H), Image.BICUBIC), dtype=np.float32)
    val = 0.92 + 0.12 * (n1 - 0.5) + grain * 0.5 + sweep + streak * 0.28
    arr = np.clip(base_rgb[None, None, :] * val[..., None], 0, 1)
    # subtle lighter center / darker perimeter for richness
    vx = (xx / W - 0.5) * 2.0
    vy = (yy / H - 0.5) * 2.0
    edge = np.clip(1.0 - 0.10 * (vx * vx + vy * vy * 0.7), 0.86, 1.0)
    arr *= edge[..., None]
    img = Image.fromarray((arr * 255).astype(np.uint8), "RGB").convert("RGBA")

    # --- subtle watermarked brand marks on each half
    wm = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    wd = ImageDraw.Draw(wm)
    cream = (236, 242, 236)
    f_big = F("Fredoka-Bold.ttf", 186)
    f_small = F("Fredoka-SemiBold.ttf", 52)
    for idx, cy in enumerate((H * 0.24, H * 0.76)):
        # draw each mark on a tile so the near-end mark can be rotated 180 deg and read upright by the player
        tile = Image.new("RGBA", (1240, 360), (0, 0, 0, 0))
        td = ImageDraw.Draw(tile)
        td.text((620, 124), "CHOPPERS", font=f_big, fill=cream + (42,), anchor="mm")
        td.text((620, 254), "T O U R N A M E N T   S E R I E S", font=f_small, fill=cream + (48,), anchor="mm")
        for sgn in (-1, 1):
            td.line([(620 + sgn * 498, 140), (620 + sgn * 606, 140)], fill=cream + (44,), width=6)
        if idx == 0:
            tile = tile.rotate(180)
        wm.alpha_composite(tile, (W // 2 - 620, int(cy - 180)))
    img = Image.alpha_composite(img, wm)
    d = ImageDraw.Draw(img)

    # --- lines (mm -> px)
    sx = W / 1.525  # 1343 px/m
    sy = H / 2.74   # 1495 px/m ~ similar
    lw = int(round(0.020 * (sx + sy) * 0.5))  # 20mm
    margin_x = int(round(0.020 * sx))
    margin_y = int(round(0.020 * sy))
    line_col = (242, 246, 240, 255)
    shadow = (4, 26, 46, 150)
    # subtle print shadow under lines
    d.rectangle([margin_x, margin_y + 3, W - margin_x, margin_y + lw + 3], outline=None)
    # outer boundary (centerlines inset by 20mm line width so outer edge at 20mm from table edge)
    x0, y0 = margin_x, margin_y
    x1, y1 = W - margin_x - 1, H - margin_y - 1
    # dark thin print edge + white line on top
    def rect_line(box, width, col):
        bx0, by0, bx1, by1 = box
        d.rectangle([bx0, by0, bx1, by0 + width - 1], fill=col)
        d.rectangle([bx0, by1 - width + 1, bx1, by1], fill=col)
        d.rectangle([bx0, by0, bx0 + width - 1, by1], fill=col)
        d.rectangle([bx1 - width + 1, by0, bx1, by1], fill=col)
    # shadow edge
    rect_line((x0 + 2, y0 + 3, x1 + 2, y1 + 3), lw, shadow)
    rect_line((x0, y0, x1, y1), lw, line_col)
    # crisp inner bevel highlight / slight shade for printed depth
    rect_line((x0, y0, x1, y1), 3, (255, 255, 255, 235))
    rect_line((x0, y1 - 3, x1, y1), 3, (205, 215, 215, 200))
    rect_line((x1 - 3, y0, x1, y1), 3, (205, 215, 215, 200))
    # center line 3mm
    cw = max(3, int(round(0.003 * sx)))
    cx = W // 2
    d.rectangle([cx - cw // 2 + 1, y0 + lw, cx + cw // 2 + 1 + 1, y1 - lw], fill=shadow)
    d.rectangle([cx - cw // 2, y0 + lw, cx + cw // 2, y1 - lw], fill=line_col)
    d.rectangle([cx - cw // 2, y0 + lw, cx - cw // 2 + 1, y1 - lw], fill=(255, 255, 255, 220))
    # micro wear on lines: tiny noise erosion
    out = np.asarray(img.convert("RGB"), dtype=np.float32) / 255.0
    np.random.seed(99)
    # faint dust speckle, keeps lines photo-real without losing crispness
    speck = np.random.default_rng(5).normal(0, 0.012, (H // 2, W // 2)).astype(np.float32)
    speck = np.asarray(Image.fromarray(speck).resize((W, H), Image.BICUBIC), dtype=np.float32)
    out = np.clip(out + speck[..., None] * 0.5, 0, 1)
    save_rgb(Image.fromarray((out * 255).astype(np.uint8), "RGB"), "table_top.png")

    # --- normal map: fine woven-paint/micro grain
    h, w = 1024, 2048
    f1 = fbm(h, w, scales=(8, 4, 2), weights=(0.35, 0.4, 0.25), seed=77)
    f2 = fbm(h, w, scales=(64, 32), weights=(0.6, 0.4), seed=78)
    height = f1 * 0.55 + f2 * 0.25
    save_rgb(normal_from_height(height, strength=5.2), "table_top_normal.png")


def make_net_tape():
    # 2048 x 256 top canvas band
    W, H = 2048, 256
    lin = load_src("rough_linen_Diffuse.jpg").resize((1024, 1024), Image.LANCZOS)
    tile = tint_scale(lin, (0.98, 0.98, 0.94), sat=0.05, bright=1.24, contrast=1.08)
    base = Image.new("RGB", (W, H))
    for x in range(0, W, 1024):
        base.paste(tile.resize((1024, 1024), Image.LANCZOS).crop((0, 380, 1024, 636)), (x, 0))
    arr = np.asarray(base, dtype=np.float32) / 255.0
    yy = np.arange(H, dtype=np.float32)[:, None] / H
    # slight vertical shading: top highlight, bottom shadow
    sh = 1.04 - 0.10 * yy
    arr = np.clip(arr * sh[..., None], 0, 1)
    im = Image.fromarray((arr * 255).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(im)
    # stitched edges
    for y in (14, H - 16):
        d.line([(0, y), (W, y)], fill=(175, 172, 158, 200), width=3)
        for x in range(10, W, 32):
            d.line([(x, y - 5), (x + 10, y + 5)], fill=(120, 118, 108, 180), width=2)
    # clean navy wordmark repeated at center and sides
    f_main = F("Fredoka-Bold.ttf", 62)
    f_sub = F("Fredoka-SemiBold.ttf", 26)
    for cx in (W // 2, W // 4, 3 * W // 4):
        d.text((cx, H // 2 - 12), "CHOPPERS", font=f_main, fill=(24, 54, 66, 225), anchor="mm")
        d.text((cx, H // 2 + 40), "OFFICIAL MATCH NET", font=f_sub, fill=(24, 54, 66, 160), anchor="mm")
    # small brand stripes
    for cx in (W // 2, W // 4, 3 * W // 4):
        for sgn in (-1, 1):
            x = cx + sgn * 212
            d.rounded_rectangle([x - 54, H // 2 - 5, x + 54, H // 2 + 5], radius=5, fill=(232, 169, 46, 220))
    save_rgb(im.convert("RGB"), "net_tape_canvas.png")


def make_apron_plate():
    W, H = 1024, 256
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # dark forest plaque with double gold trim
    d.rounded_rectangle([4, 4, W - 5, H - 5], radius=40, fill=(21, 46, 42, 255))
    d.rounded_rectangle([10, 10, W - 11, H - 11], radius=34, outline=(222, 177, 91, 235), width=5)
    d.rounded_rectangle([26, 26, W - 27, H - 27], radius=24, outline=(222, 177, 91, 90), width=2)
    f_big = F("Fredoka-Bold.ttf", 112)
    f_sm = F("Fredoka-SemiBold.ttf", 32)
    d.text((W // 2, H // 2 - 20), "CHOPPERS", font=f_big, fill=(250, 241, 214, 255), anchor="mm")
    d.text((W // 2, H // 2 + 68), "T O U R N A M E N T   S E R I E S", font=f_sm, fill=(229, 189, 108, 240), anchor="mm")
    # small diamond accents
    for cx in (130, W - 130):
        d.polygon([(cx, 84), (cx + 18, 102), (cx, 120), (cx - 18, 102)], fill=(229, 189, 108, 235))
        d.polygon([(cx, 132), (cx + 18, 150), (cx, 168), (cx - 18, 150)], fill=(229, 189, 108, 160))
    save_rgb(img, "table_apron_plate.png")


# ======================================================================
# 2. Paddle rubber + normal maps
# ======================================================================
PADDLES = [
    dict(id="crimson", name="CLASSIC CRIMSON", front="#C82331", front2="#981420", back="#251B1F", accent="#F2C56A", handle="#8A5A2E", logo="#FFF6E2"),
    dict(id="azure", name="AZURE TIDE", front="#1978B6", front2="#0F5587", back="#122530", accent="#75D8E8", handle="#0F3B54", logo="#F3FBFF"),
    dict(id="solar", name="SOLAR FLARE", front="#E7741B", front2="#B8500C", back="#2A1B12", accent="#FFD66B", handle="#5E2E12", logo="#FFF7E2"),
    dict(id="apex", name="GOLDEN APEX", front="#D9A424", front2="#A77410", back="#1B221C", accent="#FFE08A", handle="#2D2618", logo="#1D241E"),
    dict(id="violet", name="ULTRA VIOLET", front="#6E42B6", front2="#4A2683", back="#201631", accent="#D8B7FF", handle="#2A1B46", logo="#FBF6FF"),
    dict(id="ice", name="CHAMPION'S ICE", front="#DDE9ED", front2="#B7CDD5", back="#1F3440", accent="#7FD7E4", handle="#D7E0E4", logo="#102733"),
]


def make_rubber_normal():
    S = 1024
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    cell = 16.0
    # staggered pimple lattice
    for row_off in (0.0, cell * 0.5):
        pass
    fx = (xx + (np.floor(yy / cell) % 2) * 8.0) % cell - cell * 0.5
    fy = yy % cell - cell * 0.5
    r = np.sqrt(fx * fx + fy * fy)
    bump = np.clip(1.0 - (r / 5.2) ** 2, 0.0, 1.0) ** 1.25
    grain = np.random.default_rng(13).normal(0, 0.025, (S, S)).astype(np.float32)
    height = bump * 0.85 + grain + fbm(S, S, scales=(64, 32), weights=(0.6, 0.4), seed=14) * 0.12
    save_rgb(normal_from_height(height, strength=3.0), "rubber_normal.png")


def rubber_base(S, c1, c2, back=False):
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    nx = (xx / S - 0.5) * 2.0
    ny = (yy / S - 0.5) * 2.0
    rr = np.sqrt(nx * nx + ny * ny)
    # vertical gradient + radial light/vignette
    grad = np.clip((yy / S) * 0.35 + 0.9, 0, 1.2)
    col = np.array(hexrgb(c1), dtype=np.float32) / 255.0
    col2 = np.array(hexrgb(c2), dtype=np.float32) / 255.0
    mixv = np.clip((ny + 1.0) * 0.5, 0, 1)[..., None]
    base = col[None, None, :] * (1 - mixv * 0.55) + col2[None, None, :] * (mixv * 0.55)
    light = 1.06 - 0.16 * np.clip(rr, 0, 1.2) ** 1.8 + 0.04 * (-ny)
    arr = np.clip(base * light[..., None], 0, 1)
    # pimple micro-shading (subtle raised dots)
    cell = 16.0
    fx = (xx + (np.floor(yy / cell) % 2) * 8.0) % cell - cell * 0.5
    fy = yy % cell - cell * 0.5
    bump = np.clip(1.0 - (np.sqrt(fx * fx + fy * fy) / 6.0) ** 2, 0.0, 1.0)
    arr += (bump[..., None] - 0.35) * 0.045
    # fine rubber grain
    gr = np.random.default_rng(21).normal(0, 0.018, (S, S)).astype(np.float32)
    arr = np.clip(arr + gr[..., None], 0, 1)
    return Image.fromarray((arr * 255).astype(np.uint8), "RGB").convert("RGBA")


def draw_paddle_face(spec, front=True):
    """Plain pro rubber topsheet — pure colour with real pimple grain and moulded sheen.

    Real rackets leave the rubber unprinted, so every paddle face is kept completely
    empty (no wordmarks, labels, pinstripes or ribbons)."""
    S = 1024
    if front:
        im = rubber_base(S, spec["front"], spec["front2"], back=False)
    else:
        im = rubber_base(S, spec["back"], "#0F1418", back=True)
    ed = np.asarray(im.convert("RGB")).astype(np.float32) / 255.0
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    nx = (xx / S - 0.5) * 2.0
    ny = (yy / S - 0.5) * 2.0
    rr = np.sqrt(nx * nx + ny * ny)
    # soft moulded roll-off toward the cut edge so the sheet reads as die-cut rubber
    edge_dark = 1.0 - 0.20 * np.clip((rr - 0.80) / 0.20, 0, 1)
    ed *= edge_dark[..., None]
    # faint satin sheen band sweeping across the topsheet (no graphics)
    sheen = 0.028 * np.clip(1.0 - np.abs((nx * 0.72 + ny * 0.72) + 0.18) * 1.55, 0, 1)
    ed = np.clip(ed + sheen[..., None], 0, 1)
    return Image.fromarray((ed * 255).astype(np.uint8), "RGB")


def _spaced_text(draw, cx, y, text, font, fill, spacing=8):
    widths = [draw.textbbox((0, 0), ch, font=font)[2] - draw.textbbox((0, 0), ch, font=font)[0] for ch in text]
    total = sum(widths) + spacing * (len(text) - 1)
    x = cx - total * 0.5
    asc, desc = font.getmetrics()
    for ch, w in zip(text, widths):
        draw.text((x, y - (asc + desc) * 0.5 + 1), ch, font=font, fill=fill)
        x += w + spacing


def make_rubber_textures():
    make_rubber_normal()
    for i, spec in enumerate(PADDLES):
        save_rgb(draw_paddle_face(spec, front=True), f"rubber_front_{i}.png")
        save_rgb(draw_paddle_face(spec, front=False), f"rubber_back_{i}.png")


# ======================================================================
# 3. Ball
# ======================================================================
def make_ball():
    """High-legibility match ball: warm white with bold seams, print arcs and four logos.
    The asymmetric markings make forward roll (topspin) and reverse roll (backspin) obvious in play."""
    W, H = 1024, 512
    base = hexrgb("#F8F5EA")
    arr = np.ones((H, W, 3), dtype=np.float32) * (np.array(base, dtype=np.float32) / 255.0)[None, None, :]
    # subtle matte plastic mottling
    n = fbm(H, W, scales=(64, 32, 8), weights=(0.5, 0.3, 0.2), seed=31)
    arr *= (0.965 + 0.055 * n)[..., None]
    # alternating pale panels by longitude make rotation readable across the whole surface
    u = np.linspace(0, 1, W, endpoint=False)[None, :]
    panel = np.floor(u * 8).astype(np.int32) % 2
    tint = np.array([1.0, 0.955, 0.93], dtype=np.float32)  # warm cream alternate panels
    arr *= np.where(panel[..., None] == 1, tint[None, None, :], 1.0)
    im = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(im, "RGBA")
    teal = (36, 92, 82, 225)
    green = (47, 107, 94, 215)
    orange = (232, 134, 34, 235)
    gold = (246, 190, 86, 230)

    # bold longitudinal seams (8 panels -> visible seams every 45 deg)
    for k in range(8):
        x = int(k * W / 8)
        d.rectangle([x - 5, 0, x + 5, H], fill=(58, 104, 94, 150 if k % 2 == 0 else 95))
        d.line([(x - 3, 0), (x - 3, H)], fill=(255, 255, 250, 110), width=2)
    # equator mould seam (thick, dark, with highlight)
    d.rectangle([0, H // 2 - 6, W, H // 2 + 6], fill=(48, 96, 86, 205))
    d.line([(0, H // 2 - 4), (W, H // 2 - 4)], fill=(255, 255, 250, 135), width=2)

    # two sweeping print arcs (orange upper, teal lower) + chevrons: unmistakable rolling direction
    for x in range(-40, W + 40, 8):
        yy = H * 0.215 + 26 * math.sin((x / W) * math.pi * 4.0 + 0.5)
        d.ellipse([x - 7, yy - 7, x + 7, yy + 7], fill=orange if (x // 8) % 3 else gold)
        yy2 = H * 0.785 + 24 * math.sin((x / W) * math.pi * 4.0 - 0.7)
        d.ellipse([x - 6, yy2 - 6, x + 6, yy2 + 6], fill=teal if (x // 8) % 2 else (61, 142, 128, 230))

    # four prominent logo marks around the equator
    f1 = F("Fredoka-Bold.ttf", 92)
    f2 = F("Fredoka-SemiBold.ttf", 23)
    for i, cx in enumerate((int(W * 0.125), int(W * 0.375), int(W * 0.625), int(W * 0.875))):
        # clear little cream label patch so logo stays crisp over panels/seams
        d.rounded_rectangle([cx - 104, H // 2 - 78, cx + 104, H // 2 + 62], radius=26, fill=(250, 247, 236, 238), outline=(226, 154, 66, 220), width=4)
        d.text((cx, H // 2 - 20), "TTC", font=f1, fill=green, anchor="mm")
        _spaced_text(d, cx, H // 2 + 42, "CHOPPERS · 40+", f2, orange, spacing=1)
        d.arc([cx - 94, H // 2 - 68, cx - 36, H // 2 - 10], 150, 285, fill=orange, width=7)
        d.arc([cx + 36, H // 2 - 68, cx + 94, H // 2 - 10], 255, 30, fill=orange, width=7)
    save_rgb(im.convert("RGB"), "ball.png")


# ======================================================================
# 4. Foliage alpha cards + tileable hedge
# ======================================================================
def leaf_shape(draw, cx, cy, length, width, angle, col, vein_col=None, kind="oak"):
    """Draw a single stylised leaf as rotated polygon."""
    pts = []
    if kind == "oak":
        # lobed oak-ish outline
        lobes = [(0.0, 0.0), (0.12, 0.26), (0.26, 0.42), (0.36, 0.26), (0.50, 0.46), (0.64, 0.26),
                 (0.78, 0.36), (0.90, 0.16), (1.0, 0.0), (0.90, -0.16), (0.78, -0.36), (0.64, -0.26),
                 (0.50, -0.46), (0.36, -0.26), (0.26, -0.42), (0.12, -0.26)]
    elif kind == "birch":
        lobes = [(0.0, 0.0), (0.18, 0.30), (0.42, 0.48), (0.64, 0.38), (0.84, 0.22), (1.0, 0.0),
                 (0.84, -0.22), (0.64, -0.38), (0.42, -0.48), (0.18, -0.30)]
    else:
        lobes = [(0.0, 0.0), (0.25, 0.34), (0.55, 0.42), (0.82, 0.26), (1.0, 0.0),
                 (0.82, -0.26), (0.55, -0.42), (0.25, -0.34)]
    c, s = math.cos(angle), math.sin(angle)
    for (u, v) in lobes:
        px = cx + (u * length) * c - (v * length) * s
        py = cy + (u * length) * s + (v * length) * c
        pts.append((px, py))
    draw.polygon(pts, fill=col)
    if vein_col is not None:
        ex = cx + length * c
        ey = cy + length * s
        draw.line([(cx, cy), (ex, ey)], fill=vein_col, width=max(1, int(length * 0.035)))


def make_leaf_cluster(name, S=1024, kind="oak", base_cols=((35, 86, 26), (89, 146, 39)), n_leaves=68, seed=1):
    ss = 2
    W = S * ss
    r = random.Random(seed)
    im = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx0 = cy0 = W / 2
    # create cluster by rejection sampling inside a soft disk (denser center, irregular edge)
    leaves = []
    for _ in range(n_leaves * 4):
        if len(leaves) >= n_leaves:
            break
        rad = (r.random() ** 0.62) * W * 0.43
        ang = r.uniform(0, math.tau)
        x = cx0 + math.cos(ang) * rad * r.uniform(0.85, 1.18)
        y = cy0 + math.sin(ang) * rad * r.uniform(0.82, 1.05)
        leaves.append((rad, x, y))
    leaves.sort(key=lambda t: t[0])  # outer first, inner on top for depth
    for rad, x, y in leaves:
        # outer darker, inner sunlit
        depth = 1.0 - min(1.0, rad / (W * 0.44))
        t = 0.25 + 0.65 * depth + r.uniform(-0.18, 0.18)
        t = max(0.0, min(1.0, t))
        c0, c1 = base_cols
        col = tuple(int(c0[k] + (c1[k] - c0[k]) * t + r.uniform(-10, 10)) for k in range(3))
        col = tuple(max(0, min(255, v)) for v in col)
        angle = r.uniform(0, math.tau)
        length = r.uniform(W * 0.095, W * 0.155) * (0.80 + 0.34 * (1 - rad / (W * 0.45)))
        width = length * r.uniform(0.80, 1.05)
        vein = tuple(min(255, v + 24) for v in col) + (170,)
        leaf_shape(d, x, y, length, width, angle, col + (255,), vein, kind=kind)
    im = im.resize((S, S), Image.LANCZOS)
    save_rgb(im, name)
    return im


def make_pine_needles():
    S = 512
    ss = 2
    W = S * ss
    r = random.Random(42)
    im = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # 7 radiating branchlets from the center-bottom-ish; each with sub-twigs and dense needles
    cx, cy = W * 0.5, W * 0.56
    branches = []
    for k in range(11):
        ang = -math.pi * 0.5 + (k - 5) * 0.27 + r.uniform(-0.10, 0.10)
        length = W * r.uniform(0.28, 0.44) * (0.85 + 0.25 * (1 - abs(k - 4) / 4.0))
        branches.append((ang, length))
    for bi, (ang, length) in enumerate(branches):
        # curved branch as polyline
        pts = []
        a = ang
        x, y = cx, cy
        steps = 12
        for si in range(steps + 1):
            pts.append((x, y))
            a += r.uniform(-0.055, 0.055) * (1 if bi % 2 == 0 else -1) * 0.8
            x += math.cos(a) * length / steps
            y += math.sin(a) * length / steps
        # draw twig
        d.line(pts, fill=(72, 52, 34, 255), width=int(W * 0.009))
        # needles along both sides
        for si, (px, py) in enumerate(pts[1:]):
            tpos = si / steps
            n_count = 22
            for n in range(n_count):
                na = a + r.choice((-1, 1)) * r.uniform(0.55, 1.30)
                nl = W * r.uniform(0.052, 0.092) * (1.05 - 0.35 * tpos)
                x2 = px + math.cos(na) * nl
                y2 = py + math.sin(na) * nl
                g = r.uniform(0, 1)
                col = (int(46 + 58 * g), int(108 + 74 * g), int(50 + 38 * g), 255)
                d.line([(px, py), (x2, y2)], fill=col, width=max(2, int(W * 0.0052)))
    im = im.resize((S, S), Image.LANCZOS)
    save_rgb(im, "pine_needles.png")


def make_hedge_texture():
    S = 1024
    ss = 2
    W = S * ss
    r = random.Random(8)
    im = Image.new("RGBA", (W, W), (24, 60, 24, 255))
    d = ImageDraw.Draw(im)
    # dense small leaves filling tile; wrap edges by drawing 3x3 periodic copies of leaves
    leaves = []
    for _ in range(1500):
        x = r.uniform(0, W)
        y = r.uniform(0, W)
        ang = r.uniform(0, math.tau)
        ln = r.uniform(W * 0.034, W * 0.062)
        g = r.uniform(0, 1)
        col = (int(26 + 44 * g), int(78 + 68 * g), int(30 + 32 * g), 255)
        leaves.append((x, y, ang, ln, col))
    # draw with wrap-around offsets for seamless tiling
    for (x, y, ang, ln, col) in leaves:
        for ox in (-W, 0, W):
            for oy in (-W, 0, W):
                if -ln < x + ox < W + ln and -ln < y + oy < W + ln:
                    leaf_shape(d, x + ox, y + oy, ln, ln * 0.85, ang, col, tuple(min(255, v + 18) for v in col[:3]) + (160,), kind="birch")
    im = im.resize((S, S), Image.LANCZOS).convert("RGB")
    save_rgb(im, "hedge_leaf.png")
    # normal map from luminance edges
    lum = np.asarray(im.convert("L"), dtype=np.float32) / 255.0
    lum = np.asarray(Image.fromarray((lum * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2)), dtype=np.float32) / 255.0
    save_rgb(normal_from_height(lum, strength=6.0), "hedge_leaf_normal.png")


def make_foliage():
    make_leaf_cluster("leaf_oak.png", 1024, "oak", ((30, 78, 26), (112, 168, 50)), 170, seed=3)
    make_leaf_cluster("leaf_birch.png", 1024, "birch", ((58, 116, 32), (166, 200, 68)), 185, seed=5)
    make_leaf_cluster("leaf_gold.png", 1024, "birch", ((118, 90, 24), (228, 178, 60)), 175, seed=6)
    make_pine_needles()
    make_hedge_texture()


def make_sign_board():
    W, H = 1024, 320
    arr = np.zeros((H, W, 3), dtype=np.float32)
    arr[:, :] = np.array(hexrgb("#1C4639"), dtype=np.float32) / 255.0
    n = fbm(H, W, scales=(64, 16, 4), weights=(0.4, 0.35, 0.25), seed=55)
    # horizontal painted-wood streak detail
    streak = np.random.default_rng(56).normal(0, 0.028, (H // 4, W // 48)).astype(np.float32)
    streak = np.asarray(Image.fromarray(streak).resize((W, H), Image.BICUBIC), dtype=np.float32)
    arr *= (0.90 + 0.18 * n + streak * 0.55)[..., None]
    img = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([18, 18, W - 19, H - 19], radius=36, outline=(233, 194, 112, 235), width=7)
    d.rounded_rectangle([36, 36, W - 37, H - 37], radius=26, outline=(233, 194, 112, 110), width=2)
    f1 = F("Fredoka-Bold.ttf", 128)
    f2 = F("Fredoka-SemiBold.ttf", 38)
    d.text((W // 2, 128), "CHOPPERS", font=f1, fill=(250, 241, 217, 255), anchor="mm")
    _spaced_text(d, W // 2, 222, "PLAY THE CHOPPERS GAME", f2, (233, 194, 112, 245), spacing=8)
    for cx in (120, W - 120):
        d.polygon([(cx, 82), (cx + 20, 104), (cx, 126), (cx - 20, 104)], fill=(233, 194, 112, 220))
        d.polygon([(cx, 136), (cx + 20, 158), (cx, 180), (cx - 20, 158)], fill=(233, 194, 112, 150))
    save_rgb(img, "sign_board.png")


SECTIONS = [
    ("skies", copy_skies),
    ("ground", make_ground_textures),
    ("pbr", make_pbr_sources),
    ("table", make_table_top),
    ("net", make_net_tape),
    ("apron", make_apron_plate),
    ("paddles", make_rubber_textures),
    ("ball", make_ball),
    ("foliage", make_foliage),
    ("sign", make_sign_board),
]

if __name__ == "__main__":
    import sys
    wanted = sys.argv[1:]
    if not wanted:
        for _, fn in SECTIONS:
            fn()
        print("NATURAL TEXTURES DONE")
    else:
        table = dict(SECTIONS)
        for key in wanted:
            table[key]()
        print("NATURAL TEXTURES DONE:", " ".join(wanted))
