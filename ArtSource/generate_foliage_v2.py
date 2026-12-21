"""v2 foliage card textures: dense full-card branch clusters (oak, birch, golden maple) and a fir bough spray.
Outputs 1024x1024 RGBA PNGs to Resources/Textures. Run: python3 generate_foliage_v2.py
"""
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Textures")
S = 1024
SS = 2
W = S * SS


def save(im, name):
    im = im.resize((S, S), Image.LANCZOS)
    im.save(os.path.join(OUT, name))
    print("FOL", name, im.size)


def leaf_poly(cx, cy, length, width, angle, kind="oak"):
    pts = []
    if kind == "oak":
        lobes = [(0.0, 0.0), (0.10, 0.30), (0.20, 0.20), (0.30, 0.52), (0.41, 0.30), (0.52, 0.58), (0.63, 0.32), (0.76, 0.44),
                 (0.86, 0.20), (1.0, 0.0), (0.86, -0.20), (0.76, -0.44), (0.63, -0.32), (0.52, -0.58), (0.41, -0.30), (0.30, -0.52),
                 (0.20, -0.20), (0.10, -0.30)]
    elif kind == "birch":
        lobes = [(0.0, 0.0), (0.10, 0.16), (0.22, 0.20), (0.30, 0.42), (0.42, 0.34), (0.52, 0.56), (0.63, 0.36), (0.74, 0.46),
                 (0.84, 0.26), (0.93, 0.20), (1.0, 0.0), (0.93, -0.20), (0.84, -0.26), (0.74, -0.46), (0.63, -0.36), (0.52, -0.56),
                 (0.42, -0.34), (0.30, -0.42), (0.22, -0.20), (0.10, -0.16)]
    else:  # maple
        lobes = [(0.0, 0.0), (0.16, 0.22), (0.28, 0.14), (0.40, 0.62), (0.50, 0.36), (0.62, 0.50), (0.68, 0.28), (0.80, 0.70),
                 (0.88, 0.36), (1.0, 0.0), (0.88, -0.36), (0.80, -0.70), (0.68, -0.28), (0.62, -0.50), (0.50, -0.36), (0.40, -0.62),
                 (0.28, -0.14), (0.16, -0.22)]
    c, s = math.cos(angle), math.sin(angle)
    for (u, v) in lobes:
        pts.append((cx + (u * length) * c - (v * width) * s, cy + (u * length) * s + (v * width) * c))
    return pts


def draw_leaf(d, cx, cy, length, width, angle, col, kind):
    d.polygon(leaf_poly(cx, cy, length, width, angle, kind), fill=col)
    # midrib & a few side veins
    c, s = math.cos(angle), math.sin(angle)
    x1, y1 = cx + length * 0.94 * c, cy + length * 0.94 * s
    vcol = tuple(min(255, v + 30) for v in col[:3]) + (170,)
    d.line([(cx, cy), (x1, y1)], fill=vcol, width=max(2, int(width * 0.09)))
    for k in (0.30, 0.50, 0.70):
        px, py = cx + length * k * c, cy + length * k * s
        for sgn in (-1, 1):
            a2 = angle + sgn * 0.85
            d.line([(px, py), (px + length * 0.17 * math.cos(a2), py + length * 0.17 * math.sin(a2))], fill=vcol, width=max(1, int(width * 0.05)))


def twig(d, pts, col, w):
    for i in range(len(pts) - 1):
        d.line([pts[i], pts[i + 1]], fill=col, width=max(1, int(w * (1 - 0.5 * i / max(1, len(pts) - 1)))))
    r = w * 0.5
    d.ellipse([pts[-1][0] - r, pts[-1][1] - r, pts[-1][0] + r, pts[-1][1] + r], fill=col)


def build_branch_cluster(name, kind, palettes, n_branches=11, n_leaves=240, leaf_len=(0.17, 0.27), seed=1, twig_col=(74, 54, 36)):
    """Full-card cluster: several twigs radiating from the lower-left / centre, densely packed with leaves."""
    r = random.Random(seed)
    im = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = W * 0.5, W * 0.52
    branches = []
    for b in range(n_branches):
        ang = 2 * math.pi * b / n_branches + r.uniform(-0.25, 0.25)
        length = W * r.uniform(0.30, 0.44)
        x, y = cx + r.uniform(-0.04, 0.04) * W, cy + r.uniform(-0.04, 0.04) * W
        pts = [(x, y)]
        a = ang
        steps = 9
        for si in range(steps):
            a += r.uniform(-0.09, 0.09) + (0.05 if math.sin(ang) >= 0 else -0.025)
            x += math.cos(a) * length / steps
            y += math.sin(a) * length / steps
            # keep inside the card a little
            pts.append((x, y))
        branches.append((pts, ang))
    # base fill: lots of back-layer leaves so the card reads as a dense bough
    leaves = []
    for (pts, ang) in branches:
        for si in range(1, len(pts)):
            t = si / (len(pts) - 1)
            px, py = pts[si]
            cnt = int(r.uniform(3.0, 4.6))
            for k in range(cnt):
                la = ang + r.choice((-1, 1)) * r.uniform(0.55, 1.65) * (1.0 - 0.25 * t)
                ll = W * r.uniform(*leaf_len) * (1.10 - 0.32 * t) * r.uniform(0.82, 1.12)
                ox, oy = px + r.gauss(0, W * 0.02), py + r.gauss(0, W * 0.02)
                leaves.append((si, t, ox, oy, ll, la))
    # extra centre filler
    for k in range(70):
        a = r.uniform(0, math.tau); rr = (r.random() ** 0.6) * W * 0.30
        leaves.append((r.randint(0, 4), r.uniform(0.1, 0.6), cx + math.cos(a) * rr, cy + math.sin(a) * rr, W * r.uniform(*leaf_len) * 0.95, a))
    leaves.sort(key=lambda L: L[0])
    # twigs first (behind back leaves)
    for (pts, ang) in branches:
        twig(d, pts, twig_col + (255,), W * 0.013)
    for idx, (si, t, ox, oy, ll, la) in enumerate(leaves):
        # depth: leaves nearer the branch tips and outer radius get brighter; inner / lower get darker & cooler
        rad = math.hypot(ox - cx, oy - cy) / (W * 0.46)
        depth = min(1.0, max(0.0, 0.28 + 0.52 * min(1.0, t + 0.15) + 0.32 * rad + r.uniform(-0.16, 0.16)))
        s0, s1 = palettes[0], palettes[-1]
        # 3-stop palette
        if len(palettes) == 3:
            if depth < 0.5:
                a, b, f = palettes[0], palettes[1], depth * 2
            else:
                a, b, f = palettes[1], palettes[2], (depth - 0.5) * 2
        else:
            a, b, f = palettes[0], palettes[1], depth
        col = tuple(max(0, min(255, int(a[k] + (b[k] - a[k]) * f + r.uniform(-12, 12)))) for k in range(3)) + (255,)
        # leaves deeper/lower get a soft darker shadow pass first
        if si < 3:
            sx, sy = ox + W * 0.008, oy + W * 0.010
            d.polygon([(px + (sx - ox) * 0.4, py + (sy - oy) * 0.4) for (px, py) in leaf_poly(ox, oy, ll, ll * 0.82, la, kind)], fill=(10, 26, 12, 70))
        draw_leaf(d, ox, oy, ll, ll * 0.86, la, col, kind)
    save(im, name)


def build_pine_bough():
    """Full-card fir bough: main stem bottom-centre to top, side twigs, dense needles."""
    r = random.Random(42)
    im = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    base = np.array([W * 0.5, W * 0.985])

    def needle_stroke(x, y, ang, ln, col, w):
        x2, y2 = x + math.cos(ang) * ln, y + math.sin(ang) * ln
        d.line([(x, y), (x2, y2)], fill=col, width=w)

    def twig_with_needles(pts, width, tscale=1.0, depth_shade=0):
        for i in range(len(pts) - 1):
            d.line([pts[i], pts[i + 1]], fill=(74, 56, 38, 255), width=max(3, int(width * (1 - 0.55 * i / (len(pts) - 1)))))
        for i in range(1, len(pts)):
            t = i / (len(pts) - 1)
            px, py = pts[i]
            dx, dy = pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]
            ang = math.atan2(dy, dx)
            cnt = 26
            for k in range(cnt):
                side = r.choice((-1, 1))
                na = ang + side * r.uniform(0.45, 1.25)
                nl = W * r.uniform(0.036, 0.064) * tscale * (1.06 - 0.35 * t)
                ox, oy = px + r.gauss(0, 3), py + r.gauss(0, 3)
                g = r.uniform(0, 1) * (0.65 + 0.35 * t) - depth_shade * 0.25
                g = max(0.0, min(1.0, g))
                # deep green -> fresh tips
                col = (int(22 + 62 * g), int(62 + 96 * g), int(34 + 48 * g), 255)
                needle_stroke(ox, oy, na, nl, col, max(2, int(W * 0.0038)))

    # main stem slightly curved
    stem = []
    x, y = base
    for i in range(15):
        t = i / 14.0
        stem.append((W * 0.5 + math.sin(t * 2.2) * W * 0.025, W * 0.985 - t * W * 0.90))
    # back side twigs (darker)
    side_twigs = []
    for ti in range(13):
        t = 0.08 + 0.86 * (ti / 12.0)
        sx, sy = W * 0.5 + math.sin(t * 2.2) * W * 0.025, W * 0.985 - t * W * 0.90
        for sgn in (-1, 1):
            ang = -math.pi * 0.5 + sgn * r.uniform(0.72, 1.08) * (1.0 - 0.22 * t)
            length = W * r.uniform(0.30, 0.40) * (1.0 - 0.45 * t) * r.uniform(0.92, 1.08)
            pts = [(sx, sy)]
            a = ang
            px, py = sx, sy
            for si in range(6):
                a += sgn * 0.07 * (1 if si > 2 else -0.4)
                px += math.cos(a) * length / 6
                py += math.sin(a) * length / 6
                pts.append((px, py))
            side_twigs.append((t, sgn, pts, length))
    side_twigs.sort(key=lambda s: s[0])
    for (t, sgn, pts, length) in side_twigs[:12]:
        twig_with_needles(pts, W * 0.007, tscale=0.82, depth_shade=1)
    twig_with_needles(stem, W * 0.010, tscale=0.9, depth_shade=1)
    for (t, sgn, pts, length) in side_twigs[12:]:
        twig_with_needles(pts, W * 0.007, tscale=0.92, depth_shade=0)
    # tip needles
    for k in range(90):
        a = r.uniform(-math.pi * 0.85, -math.pi * 0.15)
        g = r.uniform(0.55, 1.0)
        col = (int(22 + 62 * g), int(62 + 96 * g), int(34 + 48 * g), 255)
        needle_stroke(W * 0.5 + r.gauss(0, W * 0.022), W * 0.09 + r.gauss(0, W * 0.02), a, W * r.uniform(0.04, 0.07), col, max(2, int(W * 0.0038)))
    save(im, "pine_needles.png")


if __name__ == "__main__":
    # oak: deep forest green, cool shadows → sunlit yellow-green
    build_branch_cluster("leaf_oak.png", "oak", [(22, 62, 26), (58, 112, 38), (128, 168, 58)], n_branches=12, seed=3, leaf_len=(0.16, 0.26), twig_col=(70, 52, 36))
    # birch: fresh bright airy green
    build_branch_cluster("leaf_birch.png", "birch", [(44, 92, 34), (96, 148, 52), (172, 202, 78)], n_branches=12, seed=5, leaf_len=(0.15, 0.24), twig_col=(108, 92, 70))
    # golden maple: burnt amber → bright gold
    build_branch_cluster("leaf_gold.png", "maple", [(134, 62, 26), (206, 118, 34), (248, 196, 74)], n_branches=11, seed=6, leaf_len=(0.17, 0.27), twig_col=(84, 52, 34))
    build_pine_bough()
    print("FOLIAGE V2 DONE")
