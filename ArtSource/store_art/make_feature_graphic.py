"""Builds the Play Store feature graphic (1024x500) from the attached store artwork.

Source : ArtSource/store_art/feature_graphic_source.jpg  (1672x941, attached feature graphic)
Outputs: StoreListing/feature_graphic/feature_graphic_1024x500.png          (plain, cropped to 1024:500)
         StoreListing/feature_graphic/feature_graphic_1024x500_titled.png   (with TABLE TENNIS CHOPPERS logo + tagline)
         StoreListing/feature_graphic/feature_graphic_master_1672x941.png   (full-res source as PNG)

Run from anywhere:  python3 ArtSource/store_art/make_feature_graphic.py
"""
import os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "ArtSource", "store_art", "feature_graphic_source.jpg")
OUT = os.path.join(ROOT, "StoreListing", "feature_graphic")
os.makedirs(OUT, exist_ok=True)

src = Image.open(SRC).convert("RGB")
W0, H0 = src.size  # 1672 x 941
crop_h = round(W0 / (1024 / 500))  # 816
top = 60
base = src.crop((0, top, W0, top + crop_h))
base.resize((1024, 500), Image.LANCZOS).save(os.path.join(OUT, "feature_graphic_1024x500.png"))
src.save(os.path.join(OUT, "feature_graphic_master_1672x941.png"), "PNG")

FONT_DISPLAY = os.path.join(ROOT, "ArtSource", "downloads", "fonts", "Fredoka-Bold.ttf")
FONT_SEMI = os.path.join(ROOT, "ArtSource", "downloads", "fonts", "Fredoka-SemiBold.ttf")
FONT_MED = os.path.join(ROOT, "ArtSource", "downloads", "fonts", "Fredoka-Medium.ttf")


BW, BH = base.size
img = base.convert('RGBA')
d = ImageDraw.Draw(img)


def text_w(d, s, font, sp=0):
    w = 0
    for ch in s:
        bb = d.textbbox((0, 0), ch, font=font)
        w += bb[2] - bb[0] + sp
    return w - sp


def draw_spaced(d, x, y, s, font, fill, sp=0, stroke=0, stroke_fill=None, anchor_center=True):
    w = text_w(d, s, font, sp)
    if anchor_center:
        x = x - w / 2
    for ch in s:
        d.text((x, y), ch, font=font, fill=fill, stroke_width=stroke, stroke_fill=stroke_fill)
        x += d.textbbox((0, 0), ch, font=font)[2] + sp
    return w


title_font = ImageFont.truetype(FONT_SEMI, 64)
big_font = ImageFont.truetype(FONT_DISPLAY, 166)
tag_font = ImageFont.truetype(FONT_MED, 27)

CX = 760
title_y = 28
layer = Image.new('RGBA', (BW, BH), (0, 0, 0, 0))
ld = ImageDraw.Draw(layer)
draw_spaced(ld, CX, title_y, "TABLE TENNIS", title_font, (255, 247, 228, 255), sp=14)
sh = Image.new('RGBA', (BW, BH), (0, 0, 0, 0))
sd = ImageDraw.Draw(sh)
draw_spaced(sd, CX, title_y, "TABLE TENNIS", title_font, (3, 22, 82, 255), sp=14, stroke=10, stroke_fill=(3, 22, 82, 255))
img = Image.alpha_composite(img, sh)
img = Image.alpha_composite(img, layer)

big_y = 88
outline = Image.new('RGBA', (BW, BH), (0, 0, 0, 0))
od = ImageDraw.Draw(outline)
draw_spaced(od, CX, big_y, "CHOPPERS", big_font, (255, 255, 255, 255), sp=4, stroke=18, stroke_fill=(4, 24, 88, 255))
shadow = outline.filter(ImageFilter.GaussianBlur(10))
sa = np.array(shadow)
sa[..., 3] = (sa[..., 3].astype(np.float32) * 0.55).astype(np.uint8)
shadow = Image.fromarray(sa)
shift = Image.new('RGBA', (BW, BH), (0, 0, 0, 0))
shift.paste(shadow, (0, 12))
img = Image.alpha_composite(img, shift)
img = Image.alpha_composite(img, outline)

mask = Image.new('L', (BW, BH), 0)
md = ImageDraw.Draw(mask)
big_w = draw_spaced(md, CX, big_y, "CHOPPERS", big_font, 255, sp=4)
ma = np.array(mask)
ys = np.where(ma.max(axis=1) > 0)[0]
y0, y1 = ys.min(), ys.max()
t = np.clip((np.arange(BH, dtype=np.float32) - y0) / max(1, (y1 - y0)), 0, 1)[:, None]
c0 = np.array([255, 243, 176], np.float32)
c1 = np.array([255, 208, 66], np.float32)
c2 = np.array([255, 170, 28], np.float32)
col = np.where(t < 0.5, c0 + (c1 - c0) * (t / 0.5), c1 + (c2 - c1) * ((t - 0.5) / 0.5))
grad = np.zeros((BH, BW, 4), dtype=np.uint8)
grad[..., :3] = col[:, None, :].astype(np.uint8)
grad[..., 3] = ma
img = Image.alpha_composite(img, Image.fromarray(grad, 'RGBA'))

tag = "NATURAL COURTS  ·  SIX WICKED SERVES"
tag_y = 280
tl = Image.new('RGBA', (BW, BH), (0, 0, 0, 0))
td2 = ImageDraw.Draw(tl)
tsh = Image.new('RGBA', (BW, BH), (0, 0, 0, 0))
tsd = ImageDraw.Draw(tsh)
draw_spaced(tsd, CX, tag_y, tag, tag_font, (3, 22, 82, 255), sp=3, stroke=7, stroke_fill=(3, 22, 82, 255))
draw_spaced(td2, CX, tag_y, tag, tag_font, (245, 250, 255, 255), sp=3)
img = Image.alpha_composite(img, tsh)
img = Image.alpha_composite(img, tl)

out = img.convert('RGB').resize((1024, 500), Image.LANCZOS)
out.save(os.path.join(OUT, 'feature_graphic_1024x500_titled.png'))
print('feature graphics saved:', out.size, 'CHOPPERS width', big_w)
