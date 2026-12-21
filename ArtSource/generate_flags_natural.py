"""Crisp country flag sprites (336x224, rounded corners) for the rival cards.
Includes India (saffron / white / green with a 24-spoke Ashoka Chakra in navy blue).
Run: python3 generate_flags_natural.py
"""
import os, math
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Sprites", "UI")
os.makedirs(OUT, exist_ok=True)

W, H = 336, 224
SS = 4
RW, RH = W * SS, H * SS


def star(d, cx, cy, r, col):
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        rr = r if i % 2 == 0 else r * 0.42
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    d.polygon(pts, fill=col)


def save_round(im, name, radius=36):
    mask = Image.new("L", (RW, RH), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, RW - 1, RH - 1], radius=radius * SS, fill=255)
    im = im.convert("RGBA")
    im.putalpha(mask)
    im = im.resize((W, H), Image.LANCZOS)
    im.save(os.path.join(OUT, name), "PNG")
    print("FLAG", name, im.size)


def flag_india():
    im = Image.new("RGB", (RW, RH), (255, 255, 255))
    d = ImageDraw.Draw(im)
    bh = RH / 3.0
    d.rectangle([0, 0, RW, bh], fill=(255, 153, 51))            # India saffron
    d.rectangle([0, 2 * bh, RW, RH], fill=(19, 136, 8))         # India green
    cx, cy = RW / 2.0, RH / 2.0
    R = bh * 0.375                                              # chakra radius (0.75 of band height diameter)
    navy = (0, 0, 128)
    d.ellipse([cx - R, cy - R, cx + R, cy + R], fill=(255, 255, 255))
    ring_w = R * 0.20
    d.ellipse([cx - R, cy - R, cx + R, cy + R], outline=navy, width=int(ring_w))
    # 24 evenly spaced spokes from a small hub to the inner rim
    hub_r = R * 0.17
    spoke_w = max(2, int(R * 0.075))
    for k in range(24):
        a = k * math.tau / 24.0
        x0, y0 = cx + math.cos(a) * hub_r, cy + math.sin(a) * hub_r
        x1, y1 = cx + math.cos(a) * (R - ring_w * 0.55), cy + math.sin(a) * (R - ring_w * 0.55)
        d.line([(x0, y0), (x1, y1)], fill=navy, width=spoke_w)
    d.ellipse([cx - hub_r, cy - hub_r, cx + hub_r, cy + hub_r], fill=navy)
    save_round(im, "flag_ind.png")


def flag_japan():
    im = Image.new("RGB", (RW, RH), (250, 250, 250))
    d = ImageDraw.Draw(im)
    r = RH * 0.30
    d.ellipse([RW / 2 - r, RH / 2 - r, RW / 2 + r, RH / 2 + r], fill=(200, 30, 45))
    save_round(im, "flag_jpn.png")


def flag_brazil():
    im = Image.new("RGB", (RW, RH), (20, 150, 70))
    d = ImageDraw.Draw(im)
    d.polygon([(RW / 2, 28 * SS), (RW - 22 * SS, RH / 2), (RW / 2, RH - 28 * SS), (22 * SS, RH / 2)], fill=(250, 205, 40))
    r = 52 * SS
    d.ellipse([RW / 2 - r, RH / 2 - r, RW / 2 + r, RH / 2 + r], fill=(30, 60, 160))
    d.arc([RW / 2 - 60 * SS, RH / 2 - 8 * SS, RW / 2 + 92 * SS, RH / 2 + 72 * SS], 200, 280, fill=(245, 245, 245), width=4 * SS)
    save_round(im, "flag_bra.png")


def flag_sweden():
    im = Image.new("RGB", (RW, RH), (0, 106, 167))
    d = ImageDraw.Draw(im)
    d.rectangle([0, RH // 2 - 15 * SS, RW, RH // 2 + 15 * SS], fill=(254, 204, 2))
    d.rectangle([RW // 3 - 15 * SS, 0, RW // 3 + 15 * SS, RH], fill=(254, 204, 2))
    save_round(im, "flag_swe.png")


def flag_china():
    im = Image.new("RGB", (RW, RH), (222, 41, 16))
    d = ImageDraw.Draw(im)
    star(d, 36 * SS, 34 * SS, 20 * SS, (255, 222, 0))
    for (x, y) in [(66, 20), (78, 36), (78, 54), (66, 68)]:
        star(d, x * SS, y * SS, 7 * SS, (255, 222, 0))
    save_round(im, "flag_chn.png")


def flag_germany():
    im = Image.new("RGB", (RW, RH), (0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([0, RH // 3, RW, 2 * RH // 3], fill=(221, 0, 0))
    d.rectangle([0, 2 * RH // 3, RW, RH], fill=(255, 206, 0))
    save_round(im, "flag_ger.png")


def flag_france():
    im = Image.new("RGB", (RW, RH), (255, 255, 255))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, RW // 3, RH], fill=(0, 35, 149))
    d.rectangle([2 * RW // 3, 0, RW, RH], fill=(238, 42, 58))
    save_round(im, "flag_fra.png")


def flag_korea():
    im = Image.new("RGB", (RW, RH), (250, 250, 250))
    d = ImageDraw.Draw(im)
    cx, cy, r = RW / 2, RH / 2, 30 * SS
    d.pieslice([cx - r, cy - r, cx + r, cy + r], 180, 360, fill=(205, 46, 58))
    d.pieslice([cx - r, cy - r, cx + r, cy + r], 0, 180, fill=(0, 71, 160))
    r2 = 15 * SS
    d.pieslice([cx - r2, cy - r, cx + r2, cy], 180, 360, fill=(205, 46, 58))
    d.pieslice([cx - r2, cy, cx + r2, cy + r], 0, 180, fill=(0, 71, 160))
    for (tx, ty) in [(36, 32), (132, 32), (36, 80), (132, 80)]:
        for k in (-1, 0, 1):
            d.line([(tx * SS - 16 * SS, ty * SS + k * 7 * SS), (tx * SS + 16 * SS, ty * SS + k * 7 * SS + 4 * SS)], fill=(20, 20, 20), width=4 * SS)
    save_round(im, "flag_kor.png")


def flag_usa():
    im = Image.new("RGB", (RW, RH), (255, 255, 255))
    d = ImageDraw.Draw(im)
    for i in range(13):
        if i % 2 == 0:
            d.rectangle([0, i * RH / 13, RW, (i + 1) * RH / 13], fill=(178, 34, 52))
    d.rectangle([0, 0, RW * 0.42, RH * 7 / 13], fill=(60, 59, 110))
    for rr in range(4):
        for c in range(5):
            d.ellipse([(8 + c * 13) * SS, (8 + rr * 13) * SS, (12 + c * 13) * SS, (12 + rr * 13) * SS], fill=(255, 255, 255))
    save_round(im, "flag_usa.png")


def flag_spain():
    im = Image.new("RGB", (RW, RH), (170, 21, 27))
    d = ImageDraw.Draw(im)
    d.rectangle([0, RH // 4, RW, 3 * RH // 4], fill=(241, 191, 0))
    save_round(im, "flag_esp.png")


def flag_serbia():
    im = Image.new("RGB", (RW, RH), (198, 54, 60))
    d = ImageDraw.Draw(im)
    d.rectangle([0, RH // 3, RW, 2 * RH // 3], fill=(20, 52, 130))
    d.rectangle([0, 2 * RH // 3, RW, RH], fill=(250, 250, 250))
    cx, cy, r = RW / 6, RH / 2, 22 * SS
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(240, 200, 80))
    save_round(im, "flag_srb.png")


def flag_nigeria():
    im = Image.new("RGB", (RW, RH), (255, 255, 255))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, RW // 3, RH], fill=(0, 135, 81))
    d.rectangle([2 * RW // 3, 0, RW, RH], fill=(0, 135, 81))
    save_round(im, "flag_ngr.png")


if __name__ == "__main__":
    flag_india()
    flag_japan(); flag_brazil(); flag_sweden(); flag_china(); flag_germany(); flag_france()
    flag_korea(); flag_usa(); flag_spain(); flag_serbia(); flag_nigeria()
    print("FLAGS DONE")
