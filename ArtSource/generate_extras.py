"""Extra arena-specific textures: beach court, jumbotron screens, banners."""
import os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import generate_textures as gt

OUT = gt.OUT


def star(d, cx, cy, r, col, rot=-math.pi / 2, inner=0.42):
    pts = []
    for i in range(10):
        a = rot + i * math.pi / 5
        rr = r if i % 2 == 0 else r * inner
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    d.polygon(pts, fill=col)


def court_beach():
    w, h = 1024, 1536
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    base = np.zeros((h, w, 3), dtype=np.float32)
    base[:, :] = (8, 96, 104)
    n1 = gt.noise_field(w, h, 64, 101, 1.2) - 0.5
    n2 = gt.noise_field(w, h, 2, 102) - 0.5
    base += (n1 * 22 + n2 * 7)[..., None] * np.array([0.7, 1.0, 1.1])
    # subtle center glow
    r = np.sqrt(((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    base *= (1.08 - 0.22 * np.clip(r, 0, 1.3)[..., None] ** 1.5)
    img = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    ov = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(ov)
    cream = (255, 240, 212, 235); sand = (255, 214, 150, 190)
    d.rectangle([40, 40, w - 40, h - 40], outline=cream, width=18)
    d.rectangle([84, 84, w - 84, h - 84], outline=sand, width=5)
    # center sun emblem
    cx, cy = w // 2, h // 2
    for rr, alpha in [(330, 60), (250, 80), (170, 95)]:
        d.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], outline=(255, 236, 200, alpha), width=10)
    for i in range(16):
        a = 2 * math.pi * i / 16
        x0, y0 = cx + 280 * math.cos(a), cy + 280 * math.sin(a)
        x1, y1 = cx + 330 * math.cos(a), cy + 330 * math.sin(a)
        d.line([(x0, y0), (x1, y1)], fill=(255, 220, 160, 150), width=9)
    d.text((cx, cy - 20), "COSTA", font=gt.font(gt.F_COND_XBI, 190), fill=(255, 240, 214, 80), anchor="mm")
    d.text((cx, cy + 130), "SOL", font=gt.font(gt.F_COND_XBI, 190), fill=(255, 214, 150, 85), anchor="mm")
    d.text((cx, 150), "B E A C H   O P E N   ·   T T H   H I G H", font=gt.font(gt.F_RAJ_B, 44), fill=(255, 240, 214, 180), anchor="mm")
    d.text((cx, h - 150), "B E A C H   O P E N   ·   T T H   H I G H", font=gt.font(gt.F_RAJ_B, 44), fill=(255, 240, 214, 180), anchor="mm")
    # corner sun rays
    for (px, py, sx, sy) in [(40, 40, 1, 1), (w - 40, 40, -1, 1), (40, h - 40, 1, -1), (w - 40, h - 40, -1, -1)]:
        for k in range(3):
            d.arc([px - 180 + k * 0, py - 180, px + 180, py + 180], 0, 360, fill=(255, 220, 160, 60), width=6)
    img = Image.alpha_composite(img, ov).convert("RGB")
    gt.save(img, "court_beach.png")


def screen_grand():
    W, H = 1600, 900
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    t = yy / H
    c1 = np.array((5, 12, 34), dtype=np.float32); c2 = np.array((18, 34, 92), dtype=np.float32)
    col = c1 + (c2 - c1) * (t[..., None] ** 1.3)
    # radial gold glow from center bottom
    r = np.sqrt(((xx - W / 2) / 800) ** 2 + ((yy - H * 0.72) / 480) ** 2)
    col += np.clip(1 - r, 0, 1)[..., None] ** 2 * np.array((120, 78, 22))
    # diagonal light streaks
    streak = np.sin((xx * 0.55 + yy * 1.4) * 0.012)
    col += np.clip(streak, 0, 1)[..., None] * 14 * np.array((1.0, 0.85, 0.55))
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(ov)
    gold = (255, 204, 96, 255); white = (244, 248, 255, 255); blue = (100, 220, 255, 230)
    # top tag
    d.text((W / 2, 92), "T T H   H I G H   ·   W O R L D   C H A M P I O N S H I P", font=gt.font(gt.F_RAJ_B, 40), fill=blue, anchor="mm")
    # main title
    d.text((W / 2 + 6, 300 + 8), "GRAND SLAM", font=gt.font(gt.F_COND_XBI, 230), fill=(20, 40, 100, 255), anchor="mm")
    d.text((W / 2, 300), "GRAND SLAM", font=gt.font(gt.F_COND_XBI, 230), fill=white, anchor="mm")
    d.text((W / 2, 492), "F I N A L S", font=gt.font(gt.F_COND_XBI, 160), fill=gold, anchor="mm")
    d.line([(180, 592), (W - 180, 592)], fill=gold, width=5)
    d.text((W / 2, 650), "CENTER COURT  ·  WINNER TAKES THE CROWN", font=gt.font(gt.F_RAJ_SB, 46), fill=(220, 232, 255, 230), anchor="mm")
    # stars
    for i in range(4):
        for sx in (-1, 1):
            px = W / 2 + sx * (330 + i * 58)
            star(d, px, 725, 22 if i == 0 else 14, gold)
    # border frame
    d.rectangle([26, 26, W - 26, H - 26], outline=(255, 204, 96, 160), width=5)
    d.rectangle([46, 46, W - 46, H - 46], outline=(110, 225, 255, 70), width=2)
    img = Image.alpha_composite(img, ov).convert("RGB")
    # LED pixel grid
    arr = np.asarray(img).astype(np.float32)
    yg, xg = np.mgrid[0:H, 0:W]
    mask = 0.78 + 0.22 * ((np.sin(xg * math.pi / 5.0) * 0.5 + 0.5) * (np.sin(yg * math.pi / 5.0) * 0.5 + 0.5))
    arr *= mask[..., None]
    gt.save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB"), "screen_grand.png")


def screen_highlights():
    W, H = 1200, 700
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    t = xx / W
    c1 = np.array((6, 18, 48), dtype=np.float32); c2 = np.array((8, 84, 160), dtype=np.float32)
    col = c1 + (c2 - c1) * (t[..., None] * 0.8 + (yy / H)[..., None] * 0.2)
    # stripes
    stripe = ((xx * 0.6 + yy) % 220) < 30
    col[stripe] += np.array((0, 40, 70))
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(img)
    cyan = (120, 238, 255, 255); gold = (255, 204, 96, 255); white = (244, 248, 255, 255)
    d.rectangle([16, 16, W - 16, H - 16], outline=cyan, width=5)
    d.text((W / 2, 104), "HIGH GEAR", font=gt.font(gt.F_COND_XBI, 120), fill=gold, anchor="mm")
    d.text((W / 2, 222), "LIVE FROM CENTER COURT", font=gt.font(gt.F_RAJ_B, 38), fill=cyan, anchor="mm")
    # mini table graphic
    d.rounded_rectangle([330, 300, 870, 590], radius=24, outline=white, width=8)
    d.line([(600, 300), (600, 590)], fill=white, width=5)
    d.arc([520, 380, 680, 540], 0, 360, fill=gold, width=8)
    d.rectangle([315, 300, 330, 590], fill=cyan); d.rectangle([870, 300, 885, 590], fill=cyan)
    d.text((120, 600), "TTH", font=gt.font(gt.F_COND_XBI, 80), fill=white, anchor="lm")
    d.text((W - 120, 600), "FINALS", font=gt.font(gt.F_COND_XBI, 80), fill=gold, anchor="rm")
    img = img.convert("RGB")
    arr = np.asarray(img).astype(np.float32)
    yg, xg = np.mgrid[0:H, 0:W]
    arr *= (0.80 + 0.20 * ((np.sin(xg * math.pi / 5.0) * 0.5 + 0.5) * (np.sin(yg * math.pi / 5.0) * 0.5 + 0.5)))[..., None]
    gt.save(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB"), "screen_highlights.png")


def screens_neon_beach():
    # Neon secondary holo screens
    for name, text, fname, size, col, glow, sub in [
        ("screen_neon_live.png", "LIVE", gt.F_COND_XBI, 280, (255, 245, 255, 255), (255, 96, 196, 255), "NEON ROOFTOP · TTH HIGH"),
        ("screen_neon_gear.png", "HIGH GEAR", gt.F_COND_XBI, 190, (255, 242, 180, 255), (255, 150, 40, 255), "SPIN · SMASH · RISE"),
    ]:
        im = gt.neon_sign(text, fname, size, col, glow, 1024, 420, spacing=4, border=None, bg=(6, 10, 24, 255), sub=sub)
        gt.save(im.convert("RGB"), name)
    for name, text, sub, c in [
        ("screen_beach_live.png", "COSTA SOL OPEN", "LIVE FROM THE BEACH CLUB", (255, 240, 214)),
    ]:
        w, h = 1024, 420
        im = Image.new("RGB", (w, h), (6, 60, 70)); d = ImageDraw.Draw(im)
        d.rectangle([12, 12, w - 12, h - 12], outline=(255, 214, 150), width=8)
        d.text((w / 2, 160), text, font=gt.font(gt.F_COND_XBI, 145), fill=c, anchor="mm")
        d.text((w / 2, 300), sub, font=gt.font(gt.F_RAJ_B, 44), fill=(255, 214, 150), anchor="mm")
        for i in range(3):
            d.ellipse([w / 2 - 250 + i * 220, 350, w / 2 - 220 + i * 220, 380], fill=(255, 214, 150))
        gt.save(im, name)


if __name__ == "__main__":
    court_beach()
    screen_grand()
    screen_highlights()
    screens_neon_beach()
    print("EXTRAS DONE")
