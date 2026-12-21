"""Natural arena props v2 (Blender 5.x): broadleaf, birch & golden maple trees, pines, hedges,
lupin / daisy / poppy / buttercup / rose flowers, benches, gazebo, log cabin, fences, signpost, lamp posts
with hanging baskets, rocks, grass tufts, parasol, deck chair, rose arch, birdbath, firewood, beach hut,
sailboats and a lighthouse with keeper's cottage.
Run:  /Applications/Blender.app/Contents/MacOS/Blender -b --python build_nature_assets.py
"""
import bpy
import bmesh
import math
import random
import os
import sys
from mathutils import Vector, Euler, Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from blender_common import *


def M(name, rgb, rough=0.55, metallic=0.0, emit=None, emit_strength=1.0):
    return mat(name, rgb, metallic=metallic, rough=rough, emission=emit, emit_strength=emit_strength)


def origin_to_base(obj, z=0.0):
    bpy.context.scene.cursor.location = (0, 0, z)
    activate(obj)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')


def mesh_obj_local(name, verts, faces, material, uvs=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    o = link(bpy.data.objects.new(name, me))
    if material:
        set_material(o, material)
    if uvs is not None:
        uvl = me.uv_layers.new(name="UVMap")
        # uvs: list of per-vertex (u,v) in the same order as verts (only valid when verts are unshared)
        for poly in me.polygons:
            for li in poly.loop_indices:
                vi = me.loops[li].vertex_index
                uvl.data[li].uv = uvs[vi]
    return o


def loft_trunk(name, rings, material, seg=14, cap=True):
    """rings: list of (z, radius, xoff, yoff). Smooth tapering trunk with cylindrical UVs."""
    verts, faces = [], []
    for (z, r, ox, oy) in rings:
        for i in range(seg):
            a = 2 * math.pi * i / seg
            rr = r * (1.0 + 0.05 * math.sin(a * 3 + z * 2.3))
            verts.append((ox + rr * math.cos(a), oy + rr * math.sin(a), z))
    for ri in range(len(rings) - 1):
        for i in range(seg):
            j = (i + 1) % seg
            a = ri * seg + i; b = ri * seg + j; c = (ri + 1) * seg + j; d = (ri + 1) * seg + i
            faces.append((a, b, c, d))
    if cap:
        faces.append(tuple(reversed(range(seg))))
        faces.append(tuple(range((len(rings) - 1) * seg, len(rings) * seg)))
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    o = link(bpy.data.objects.new(name, me))
    set_material(o, material)
    uvl = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            v = verts[vi]
            uvl.data[li].uv = (math.atan2(v[1], v[0]) / (2 * math.pi) + 0.5, v[2] * 0.36)
    for p in me.polygons: p.use_smooth = True
    return o


def card_mesh(name, cards, material, normals_fn=None):
    """cards: list of (center Vector, right Vector, up Vector) -> quads with full 0..1 UV."""
    verts, faces, uvs = [], [], []
    for (c, r, u) in cards:
        i = len(verts)
        verts += [c - r * 0.5 - u * 0.5, c + r * 0.5 - u * 0.5, c + r * 0.5 + u * 0.5, c - r * 0.5 + u * 0.5]
        faces.append((i, i + 1, i + 2, i + 3))
        uvs += [(0, 0), (1, 0), (1, 1), (0, 1)]
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    o = link(bpy.data.objects.new(name, me))
    set_material(o, material)
    uvl = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            uvl.data[li].uv = uvs[me.loops[li].vertex_index]
    if normals_fn is not None:
        try:
            ns = [normals_fn(Vector(v.co)) for v in me.vertices]
            me.normals_split_custom_set_from_vertices(ns)
        except Exception as e:
            print("custom normals skipped", name, e)
    for p in me.polygons: p.use_smooth = True
    return o


def rot_card(center, yaw, pitch, roll, w, h):
    rot = Euler((pitch, roll, yaw), 'XYZ').to_matrix()
    return (center, rot @ Vector((w, 0, 0)), rot @ Vector((0, h, 0)))


def add_empty(name, loc):
    e = bpy.data.objects.new(name, None)
    e.empty_display_size = 0.3
    e.location = loc
    bpy.context.collection.objects.link(e)
    return e


# ======================================================================
# TREES — broadleaf, pine, far pine
# ======================================================================
def build_broadleaf(fname, height, trunk_r, canopy_z, canopy_r, leaf_size, bark_name, leaf_name, seed, n_main=8, n_cards=160, lean=0.22, style="oak"):
    clear()
    bark_mat = M(bark_name, (0.28, 0.21, 0.15), rough=0.80)
    leaf_mat = M(leaf_name, (0.16, 0.36, 0.12), rough=0.74)
    rnd = random.Random(seed)
    lean_x, lean_y = rnd.uniform(-lean, lean), rnd.uniform(-lean * 0.7, lean * 0.7)
    top_z = canopy_z + (height - canopy_z) * 0.55
    rings = []
    n_rings = 14
    for i in range(n_rings):
        t = i / (n_rings - 1.0)
        z = t * top_z
        flare = 0.95 * max(0.0, 0.13 - t) / 0.13
        r = trunk_r * (1.0 - 0.80 * t ** 1.15) * (1.0 + 0.65 * flare)
        ox = lean_x * t * 1.5 + 0.05 * math.sin(t * 4.0 + seed)
        oy = lean_y * t * 1.5 + 0.05 * math.cos(t * 3.3 + seed)
        rings.append((z, r, ox, oy))
    trunk = loft_trunk("Trunk", rings, bark_mat, seg=16)
    branch_objs = [trunk]
    clusters = []
    twig_objs = []

    def trunk_point(t):
        # interpolate trunk lean/height
        return Vector((lean_x * t * 1.5, lean_y * t * 1.5, t * top_z))

    # main branches with secondary twigs
    for bi in range(n_main):
        ang = 2 * math.pi * bi / n_main + rnd.uniform(-0.30, 0.30)
        t0 = rnd.uniform(0.48, 0.74)
        p0 = trunk_point(t0)
        rad = canopy_r * rnd.uniform(0.62, 0.94)
        cz = canopy_z + rnd.uniform(0.10, 0.88) * (height - canopy_z)
        if style == "oak" and bi % 3 == 0:
            cz -= rnd.uniform(0.35, 0.85); rad *= 1.02   # low spreading limbs
        p1 = Vector((p0.x + math.cos(ang) * rad, p0.y + math.sin(ang) * rad, cz))
        pm = p0.lerp(p1, 0.52) + Vector((0, 0, 0.34))
        w0 = max(0.045, trunk_r * rnd.uniform(0.20, 0.27))
        twig_objs.append(cyl_between("BranchA", p0, pm, w0, bark_mat, verts=10))
        twig_objs.append(cyl_between("BranchB", pm, p1, w0 * 0.62, bark_mat, verts=9))
        twig_objs.append(uv_sphere("BranchJoin", w0 * 1.02, loc=pm, material=bark_mat, segments=10, rings=6, smooth_shade=False))
        clusters.append((p1, leaf_size * rnd.uniform(0.95, 1.22)))
        clusters.append((pm + Vector((math.cos(ang + 0.7), math.sin(ang + 0.7), 0.5)) * rad * 0.35, leaf_size * rnd.uniform(0.86, 1.08)))
        # side twig
        ang2 = ang + rnd.choice((-1, 1)) * rnd.uniform(0.55, 0.95)
        pe = pm + Vector((math.cos(ang2) * rad * 0.55, math.sin(ang2) * rad * 0.55, rnd.uniform(0.35, 0.95)))
        twig_objs.append(cyl_between("Twig", pm, pe, w0 * 0.42, bark_mat, verts=7))
        clusters.append((pe, leaf_size * rnd.uniform(0.86, 1.12)))
    # inner fill clusters + crown dome
    for k in range(8):
        a = rnd.uniform(0, math.tau); rr = canopy_r * rnd.uniform(0.12, 0.55)
        clusters.append((Vector((math.cos(a) * rr, math.sin(a) * rr, canopy_z + rnd.uniform(0.35, 0.9) * (height - canopy_z))), leaf_size * rnd.uniform(0.9, 1.18)))
    clusters.append((Vector((lean_x * 1.3, lean_y * 1.3, canopy_z + (height - canopy_z) * 0.86)), leaf_size * 1.22))

    cards = []
    per = max(4, int(round(n_cards / len(clusters))))
    for (cc, sz) in clusters:
        for k in range(per):
            dirv = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 0.72))).normalized()
            pos = cc + dirv * rnd.uniform(0.18, 0.92) * sz * 0.52
            yaw = rnd.uniform(0, math.tau); pitch = rnd.uniform(-0.85, 0.85); roll = rnd.uniform(-0.9, 0.9)
            cards.append(rot_card(pos, yaw, pitch, roll, sz * rnd.uniform(0.95, 1.3), sz * rnd.uniform(0.95, 1.3)))

    center = Vector((lean_x, lean_y, canopy_z + (height - canopy_z) * 0.50))
    rx = canopy_r * 1.04 + leaf_size * 0.45
    rz = (height - canopy_z) * 0.62 + leaf_size * 0.28

    def nfn(p):
        n = Vector(((p.x - center.x) / (rx * rx), (p.y - center.y) / (rx * rx), (p.z - center.z) / (rz * rz) + 0.62))
        return n.normalized() if n.length > 1e-6 else Vector((0, 0, 1))

    leaves = card_mesh("Leaves", cards, leaf_mat, nfn)
    trunk_all = join_objects("TreeTrunk", [trunk] + twig_objs)
    origin_to_base(trunk_all, 0.0)
    origin_to_base(leaves, 0.0)
    export_fbx(os.path.join(MODEL_OUT, fname), [trunk_all, leaves])


def build_pine(fname="tree_pine.fbx", height=15.0, seed=17, radius=2.5, tiers=15, branches=7, cards_per=3.0, lean=0.18):
    clear()
    rnd = random.Random(seed)
    m_bark = M("BarkPine", (0.30, 0.22, 0.16), rough=0.82)
    m_needle = M("LeavesPine", (0.10, 0.26, 0.14), rough=0.75)
    lx, ly = rnd.uniform(-lean, lean), rnd.uniform(-lean, lean)
    rings = []
    for i in range(13):
        t = i / 12.0
        z = t * height * 0.97
        r = 0.34 * (1.0 - 0.92 * t) * (1.0 + 0.55 * max(0.0, 0.09 - t) / 0.09)
        rings.append((z, r, lx * t, ly * t))
    trunk = loft_trunk("Trunk", rings, m_bark, seg=14)
    cards = []

    def trunk_xy(z):
        t = max(0.0, min(1.0, z / (height * 0.97)))
        return lx * t, ly * t

    for ti in range(tiers):
        t = ti / max(1.0, (tiers - 1.0))
        z = height * (0.17 + 0.78 * t) + 0.05 * math.sin(ti * 1.7)
        tx, ty = trunk_xy(z)
        tier_r = radius * ((1.0 - 0.88 * t) ** 0.92) + 0.26 * (1.0 - 0.55 * t)
        nb = branches if ti < int(tiers * 0.72) else max(4, branches - 2)
        base_ang = rnd.uniform(0, math.tau) + ti * 0.72
        for bi in range(nb):
            ang = base_ang + 2 * math.pi * bi / nb + rnd.uniform(-0.18, 0.18)
            outward = Vector((math.cos(ang), math.sin(ang), 0))
            side = Vector((-math.sin(ang), math.cos(ang), 0))
            droop_base = rnd.uniform(0.24, 0.44) * (1.0 - 0.45 * t) + 0.06
            r_here = tier_r * rnd.uniform(0.86, 1.06)
            # 3 spray cards: flat radial, rolled +, rolled -
            variants = [(0.0, 0.0), (0.95, -0.05), (-0.95, 0.06)]
            for k in range(max(2, int(round(cards_per)))):
                roll_k, lift = variants[k % len(variants)]
                droop = droop_base + lift + rnd.uniform(-0.05, 0.05)
                upv = (outward * math.cos(droop) + Vector((0, 0, -math.sin(droop)))).normalized()
                rightv = side.copy()
                if roll_k != 0.0:
                    q = Matrix.Rotation(roll_k * rnd.uniform(0.86, 1.06), 3, upv)
                    rightv = (q @ rightv).normalized()
                sz_len = r_here * rnd.uniform(1.02, 1.16)
                sz_w = sz_len * rnd.uniform(0.66, 0.80)
                center = Vector((tx, ty, 0)) + outward * (r_here * 0.53) + Vector((0, 0, z - r_here * 0.10 + rnd.uniform(-0.06, 0.10)))
                cards.append((center, rightv * sz_w, upv * sz_len))
    # dense leader tip
    for k in range(max(4, int(cards_per) + 2)):
        a = k * 2.39996 + 0.4
        outward = Vector((math.cos(a) * 0.25, math.sin(a) * 0.25, 1.0)).normalized()
        rightv = Vector((-math.sin(a), math.cos(a), 0))
        c = Vector((trunk_xy(height * 0.93)[0], trunk_xy(height * 0.93)[1], height * 0.955))
        cards.append((c, rightv * 0.75, outward * 1.5))

    def nfn(p):
        n = Vector((p.x * 0.55, p.y * 0.55, 0.85))
        return n.normalized() if n.length > 1e-6 else Vector((0, 1, 0))
    leaves = card_mesh("Needles", cards, m_needle, nfn)
    origin_to_base(trunk, 0.0); origin_to_base(leaves, 0.0)
    export_fbx(os.path.join(MODEL_OUT, fname), [trunk, leaves])


# ======================================================================
# HEDGE
# ======================================================================
def build_hedge(fname="hedge.fbx", length=2.4, depth=0.82, height=1.14):
    clear()
    m = M("HedgeLeaf", (0.14, 0.34, 0.12), rough=0.82)
    o = box("Hedge", (length, depth, height), loc=(0, 0, height * 0.5), material=m, bevel=0.21, segments=5, smooth_shade=True)
    me = o.data
    if not me.uv_layers: me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    for poly in me.polygons:
        n = poly.normal
        for li in poly.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            if abs(n.z) > 0.6: u, vv = v.x * 0.52, v.y * 0.52
            elif abs(n.x) > abs(n.y): u, vv = v.y * 0.52, v.z * 0.52
            else: u, vv = v.x * 0.52, v.z * 0.52
            uv[li].uv = (u, vv)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, fname), [o])


# ======================================================================
# FLOWERS
# ======================================================================
def _sphere(name, radius, loc, material, scale=(1, 1, 1), rot=(0, 0, 0), seg=6, rings=4, smooth_shade=False):
    o = uv_sphere(name, radius, loc=loc, material=material, segments=seg, rings=rings, smooth_shade=smooth_shade)
    o.scale = scale; o.rotation_euler = rot
    activate(o); o.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.select_set(False)
    return o


def build_lupin(fname, petal_name, petal_rgb, petal2_name, petal2_rgb, seed=1, n_spikes=7):
    clear()
    rnd = random.Random(seed)
    m_p = M(petal_name, petal_rgb, rough=0.5)
    m_p2 = M(petal2_name, petal2_rgb, rough=0.5)
    m_leaf = M("LeafGreen", (0.15, 0.36, 0.10), rough=0.72)
    m_stem = M("Stem", (0.17, 0.34, 0.11), rough=0.74)
    objs = []
    # basal palm-leaf rosette
    for k in range(11):
        a = rnd.uniform(0, math.tau); rr = rnd.uniform(0.04, 0.26)
        ln = rnd.uniform(0.22, 0.34)
        tilt = rnd.uniform(0.25, 0.75)
        x, y = math.cos(a) * rr, math.sin(a) * rr
        rotm = Euler((0.0, tilt, a), 'XYZ').to_matrix()
        # each leaf = 4 narrow leaflets
        for fi in range(4):
            fa = (fi - 1.5) * 0.34
            p = Vector((x, y, 0.12)) + rotm @ Vector((math.cos(fa) * ln * 0.5, math.sin(fa) * ln * 0.5, 0))
            objs.append(_sphere("LupinLeaf", 0.5, p, m_leaf, scale=(ln * 0.42, 0.045, 0.012), rot=(0.0, tilt + 0.15, a + fa)))
    # flower spikes
    for s in range(n_spikes):
        a = rnd.uniform(0, math.tau); rr = rnd.uniform(0.0, 0.34) ** 0.8 * 0.44
        bx, by = math.cos(a) * rr, math.sin(a) * rr
        h = rnd.uniform(0.58, 0.92) * (1.0 - 0.22 * rr / 0.44)
        leanx, leany = rnd.uniform(-0.10, 0.10), rnd.uniform(-0.10, 0.10)
        objs.append(cylinder("LupinStem", 0.011, h * 0.98, loc=(bx + leanx * h * 0.45, by + leany * h * 0.45, h * 0.49), rot=(-leany, leanx, 0), material=m_stem, verts=5))
        levels = 10
        for lv in range(levels):
            t = 0.36 + 0.62 * lv / (levels - 1.0)
            z = h * t
            px, py = bx + leanx * h * t, by + leany * h * t
            rad = 0.060 * (1.0 - 0.66 * (lv / (levels - 1.0))) + 0.012
            npet = 4 if lv < 8 else 3
            for pi in range(npet):
                pa = pi * math.tau / npet + lv * 0.85 + rnd.uniform(-0.15, 0.15)
                pm = m_p if (lv + pi) % 4 != 0 else m_p2
                p = (px + math.cos(pa) * rad, py + math.sin(pa) * rad, z + rnd.uniform(-0.01, 0.01))
                sc = 0.95 - 0.42 * (lv / levels)
                objs.append(_sphere("LupinPetal", 0.5, p, pm, scale=(0.075 * sc, 0.042 * sc, 0.068 * sc), rot=(rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3), pa)))
        objs.append(_sphere("LupinTip", 0.5, (bx + leanx * h, by + leany * h, h + 0.015), m_p2, scale=(0.05, 0.05, 0.085)))
    o = join_objects("Lupin", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, fname), [o])


def build_daisy(fname="flower_daisy.fbx", seed=3, n_flowers=17):
    clear()
    rnd = random.Random(seed)
    m_petal = M("PetalWhite", (0.94, 0.92, 0.86), rough=0.5)
    m_center = M("FlowerCenter", (0.95, 0.70, 0.13), rough=0.55)
    m_leaf = M("LeafGreen", (0.15, 0.36, 0.10), rough=0.72)
    m_stem = M("Stem", (0.17, 0.34, 0.11), rough=0.74)
    objs = []
    for k in range(10):
        a = rnd.uniform(0, math.tau); rr = rnd.uniform(0.03, 0.26)
        objs.append(_sphere("DaisyLeaf", 0.5, (math.cos(a) * rr, math.sin(a) * rr, 0.055), m_leaf, scale=(rnd.uniform(0.28, 0.4), 0.11, 0.03), rot=(rnd.uniform(-0.2, 0.2), rnd.uniform(-0.15, 0.15), a)))
    for k in range(n_flowers):
        a = rnd.uniform(0, math.tau); rr = (rnd.random() ** 0.72) * 0.44
        x, y = math.cos(a) * rr, math.sin(a) * rr
        h = rnd.uniform(0.24, 0.48) * (1.0 - 0.32 * rr / 0.44)
        lx, ly = rnd.uniform(-0.12, 0.12), rnd.uniform(-0.12, 0.12)
        objs.append(cylinder("DaisyStem", 0.007, h, loc=(x + lx * h * 0.5, y + ly * h * 0.5, h * 0.5), rot=(-ly, lx, 0), material=m_stem, verts=5))
        head = Vector((x + lx * h, y + ly * h, h))
        tilt = Euler((rnd.uniform(-0.45, 0.45), rnd.uniform(-0.45, 0.45), 0.0), 'XYZ').to_matrix()
        rot = rnd.uniform(0, math.tau)
        fsize = rnd.uniform(0.085, 0.125)
        for pi in range(9):
            pa = rot + 2 * math.pi * pi / 9
            off = Vector((math.cos(pa) * fsize * 0.62, math.sin(pa) * fsize * 0.62, 0.0))
            p = head + tilt @ off
            objs.append(_sphere("DaisyPetal", 0.5, p, m_petal, scale=(fsize * 0.70, fsize * 0.27, fsize * 0.10), rot=(tilt @ Euler((0, 0, pa), 'XYZ').to_matrix()).to_euler()))
        objs.append(_sphere("DaisyCenter", fsize * 0.27, head + Vector((0, 0, 0.012)), m_center, scale=(1, 1, 0.62)))
    o = join_objects("DaisyPatch", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, fname), [o])


def build_poppy(fname="flower_poppy.fbx", seed=4, n_flowers=8):
    clear()
    rnd = random.Random(seed)
    m_red = M("PetalRed", (0.88, 0.20, 0.14), rough=0.48)
    m_orange = M("PetalOrange", (0.97, 0.46, 0.14), rough=0.48)
    m_dark = M("FlowerCenterDark", (0.07, 0.06, 0.08), rough=0.6)
    m_leaf = M("LeafGreen", (0.15, 0.36, 0.10), rough=0.72)
    m_stem = M("Stem", (0.17, 0.34, 0.11), rough=0.74)
    objs = []
    for k in range(9):
        a = rnd.uniform(0, math.tau); rr = rnd.uniform(0.03, 0.28)
        objs.append(_sphere("PoppyLeaf", 0.5, (math.cos(a) * rr, math.sin(a) * rr, 0.07), m_leaf, scale=(rnd.uniform(0.26, 0.38), 0.09, 0.035), rot=(rnd.uniform(-0.3, 0.3), rnd.uniform(-0.2, 0.2), a)))
    for k in range(n_flowers):
        a = rnd.uniform(0, math.tau); rr = (rnd.random() ** 0.7) * 0.42
        x, y = math.cos(a) * rr, math.sin(a) * rr
        h = rnd.uniform(0.42, 0.74) * (1.0 - 0.25 * rr / 0.42)
        lx, ly = rnd.uniform(-0.15, 0.15), rnd.uniform(-0.15, 0.15)
        objs.append(cylinder("PoppyStem", 0.010, h, loc=(x + lx * h * 0.5, y + ly * h * 0.5, h * 0.5), rot=(-ly, lx, 0), material=m_stem, verts=5))
        head = Vector((x + lx * h, y + ly * h, h))
        tilt = Euler((rnd.uniform(-0.5, 0.5), rnd.uniform(-0.5, 0.5), 0.0), 'XYZ').to_matrix()
        rot = rnd.uniform(0, math.tau)
        fsize = rnd.uniform(0.11, 0.15)
        pm = m_red if k % 3 != 2 else m_orange
        for pi in range(4):
            pa = rot + 2 * math.pi * pi / 4 + rnd.uniform(-0.1, 0.1)
            off = Vector((math.cos(pa) * fsize * 0.55, math.sin(pa) * fsize * 0.55, 0.012))
            p = head + tilt @ off
            objs.append(_sphere("PoppyPetal", 0.5, p, pm, scale=(fsize * 0.95, fsize * 0.80, fsize * 0.22), rot=(tilt @ Euler((0, -0.32, pa), 'XYZ').to_matrix()).to_euler()))
        objs.append(_sphere("PoppyCenter", fsize * 0.25, head + tilt @ Vector((0, 0, 0.02)), m_dark, scale=(1, 1, 0.7)))
    # a few closed buds
    for k in range(3):
        a = rnd.uniform(0, math.tau); rr = rnd.uniform(0.1, 0.36)
        h = rnd.uniform(0.3, 0.5)
        objs.append(cylinder("BudStem", 0.008, h, loc=(math.cos(a) * rr, math.sin(a) * rr, h * 0.5), rot=(rnd.uniform(-0.2, 0.2), rnd.uniform(-0.2, 0.2), 0), material=m_stem, verts=5))
        objs.append(_sphere("Bud", 0.5, (math.cos(a) * rr, math.sin(a) * rr, h + 0.02), m_red, scale=(0.055, 0.055, 0.085)))
    o = join_objects("PoppyPatch", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, fname), [o])


def build_buttercup(fname="flower_buttercup.fbx", seed=5, n_flowers=18):
    clear()
    rnd = random.Random(seed)
    m_petal = M("PetalYellow", (0.98, 0.80, 0.16), rough=0.48)
    m_center = M("FlowerCenter", (0.95, 0.62, 0.10), rough=0.55)
    m_leaf = M("LeafGreen", (0.15, 0.36, 0.10), rough=0.72)
    m_stem = M("Stem", (0.17, 0.34, 0.11), rough=0.74)
    objs = []
    for k in range(10):
        a = rnd.uniform(0, math.tau); rr = rnd.uniform(0.02, 0.24)
        objs.append(_sphere("BCLeaf", 0.5, (math.cos(a) * rr, math.sin(a) * rr, 0.06), m_leaf, scale=(rnd.uniform(0.24, 0.36), 0.12, 0.03), rot=(rnd.uniform(-0.25, 0.25), rnd.uniform(-0.15, 0.15), a)))
    for k in range(n_flowers):
        a = rnd.uniform(0, math.tau); rr = (rnd.random() ** 0.7) * 0.42
        x, y = math.cos(a) * rr, math.sin(a) * rr
        h = rnd.uniform(0.20, 0.40)
        lx, ly = rnd.uniform(-0.12, 0.12), rnd.uniform(-0.12, 0.12)
        objs.append(cylinder("BCStem", 0.006, h, loc=(x + lx * h * 0.5, y + ly * h * 0.5, h * 0.5), rot=(-ly, lx, 0), material=m_stem, verts=5))
        head = Vector((x + lx * h, y + ly * h, h))
        tilt = Euler((rnd.uniform(-0.4, 0.4), rnd.uniform(-0.4, 0.4), 0.0), 'XYZ').to_matrix()
        fsize = rnd.uniform(0.06, 0.085)
        rot = rnd.uniform(0, math.tau)
        for pi in range(5):
            pa = rot + 2 * math.pi * pi / 5
            p = head + tilt @ Vector((math.cos(pa) * fsize * 0.58, math.sin(pa) * fsize * 0.58, 0.0))
            objs.append(_sphere("BCPetal", 0.5, p, m_petal, scale=(fsize * 0.74, fsize * 0.62, fsize * 0.16), rot=(tilt @ Euler((0, 0, pa), 'XYZ').to_matrix()).to_euler()))
        objs.append(_sphere("BCCenter", fsize * 0.26, head + Vector((0, 0, 0.012)), m_center, scale=(1, 1, 0.6)))
    o = join_objects("ButtercupPatch", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, fname), [o])


def build_rose_bush(fname, petal_name, petal_rgb, seed=6, n_roses=14):
    clear()
    rnd = random.Random(seed)
    m_petal = M(petal_name, petal_rgb, rough=0.5)
    m_petal2 = M("PetalCream", (0.96, 0.90, 0.80), rough=0.5)
    m_leaf = M("LeafGreen", (0.13, 0.33, 0.09), rough=0.72)
    m_leaf2 = M("Stem", (0.17, 0.36, 0.12), rough=0.74)
    m_stem = M("WoodDark", (0.24, 0.15, 0.085), rough=0.68)
    objs = []
    # low, airy mound of many small flattened leaf sprays (not a single ball)
    for k in range(26):
        a = k * 2.39996 + rnd.uniform(-0.4, 0.4)
        rr = 0.10 + 0.30 * ((k * 0.37) % 1.0)
        zz = 0.14 + 0.40 * (1.0 - (rr / 0.40) ** 1.6) * rnd.uniform(0.65, 1.05)
        sz = rnd.uniform(0.24, 0.38) * (1.0 - 0.25 * rr / 0.4)
        objs.append(_sphere("RoseLeafSpray", 0.5, (math.cos(a) * rr, math.sin(a) * rr, zz), m_leaf if k % 3 else m_leaf2,
                            scale=(sz * 1.25, sz * 1.05, sz * 0.52), rot=(rnd.uniform(-0.35, 0.35), rnd.uniform(-0.35, 0.35), a), seg=8, rings=5))
    # a few woody stems
    for k in range(4):
        a = k * 1.6 + 0.4
        objs.append(cyl_between("RoseStem", (math.cos(a) * 0.03, math.sin(a) * 0.03, 0.0), (math.cos(a) * 0.24, math.sin(a) * 0.24, rnd.uniform(0.34, 0.48)), 0.016, m_stem, verts=6))
    # rose blooms sitting on the outer canopy
    for k in range(n_roses):
        a = k * 2.39996 + rnd.uniform(-0.35, 0.35)
        el = rnd.uniform(0.15, 1.15)   # elevation above horizontal
        rr = rnd.uniform(0.14, 0.34)
        cx = math.cos(a) * math.cos(el) * rr
        cy = math.sin(a) * math.cos(el) * rr
        cz = 0.30 + math.sin(el) * 0.26
        R = rnd.uniform(0.085, 0.12)
        pm = m_petal if k % 4 != 3 else m_petal2
        out_dir = Vector((math.cos(a) * math.cos(el), math.sin(a) * math.cos(el), math.sin(el))).normalized()
        base = Vector((cx, cy, cz))
        up = Vector((0, 0, 1))
        t1 = out_dir.cross(up); t1 = t1.normalized() if t1.length > 1e-4 else Vector((1, 0, 0))
        t2 = out_dir.cross(t1).normalized()
        for ring, (cnt, rad, tilt_amt, sc) in enumerate(((5, R * 1.0, 0.82, 0.74), (4, R * 0.64, 0.55, 0.66), (3, R * 0.34, 0.3, 0.58))):
            for pi in range(cnt):
                pa = pi * math.tau / cnt + ring * 0.7 + rnd.uniform(-0.15, 0.15)
                radial = (t1 * math.cos(pa) + t2 * math.sin(pa))
                p = base + radial * (rad * 0.50) + out_dir * (R * 0.16 * (2 - ring))
                tangent = (radial * math.cos(tilt_amt) + out_dir * math.sin(tilt_amt)).normalized()
                nrm = radial.cross(tangent)
                if nrm.length < 1e-4: nrm = radial.cross(out_dir)
                nrm = nrm.normalized()
                side = tangent.cross(nrm).normalized()
                rotm = Matrix((tangent, side, nrm)).transposed()
                objs.append(_sphere("RosePetal", 0.5, p, pm, scale=(R * sc * 0.68, R * sc * 0.56, R * sc * 0.15), rot=rotm.to_euler(), seg=6, rings=4))
        objs.append(_sphere("RoseHeart", R * 0.30, base + out_dir * R * 0.20, pm, scale=(1, 1, 0.75)))
    for k in range(4):
        a = k * 1.7
        objs.append(_sphere("RoseBud", 0.5, (math.cos(a) * 0.30, math.sin(a) * 0.30, 0.44 + 0.03 * k), m_petal, scale=(0.06, 0.06, 0.085)))
    o = join_objects("RoseBush", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, fname), [o])


# ======================================================================
# GARDEN STRUCTURES
# ======================================================================
def build_bench():
    clear()
    m_wood = M("WoodNatural", (0.46, 0.31, 0.17), rough=0.58)
    m_metal = M("MetalDark", (0.07, 0.08, 0.075), metallic=0.55, rough=0.42)
    objs = []
    L = 1.85
    for i in range(5):
        y = -0.22 + i * 0.105
        objs.append(box("SeatSlat", (L, 0.082, 0.030), loc=(0, y, 0.455 - i * 0.004), material=m_wood, bevel=0.010, segments=2))
    tilt = math.radians(-14)
    for i in range(5):
        z = 0.60 + i * 0.105
        y = 0.255 + (z - 0.55) * 0.24
        objs.append(box("BackSlat", (L, 0.075, 0.030), loc=(0, y, z), rot=(tilt, 0, 0), material=m_wood, bevel=0.010, segments=2))
    for sx in (-1, 1):
        fx = sx * 0.78
        objs.append(box("LegFront", (0.045, 0.045, 0.45), loc=(fx, -0.265, 0.225), material=m_metal, bevel=0.010))
        objs.append(box("LegBack", (0.045, 0.045, 0.92), loc=(fx, 0.285, 0.46), rot=(math.radians(-7), 0, 0), material=m_metal, bevel=0.010))
        objs.append(box("SeatRail", (0.045, 0.66, 0.045), loc=(fx, 0.01, 0.43), material=m_metal, bevel=0.010))
        objs.append(box("ArmRest", (0.050, 0.62, 0.035), loc=(fx, 0.02, 0.66), material=m_metal, bevel=0.012))
        objs.append(box("ArmPost", (0.038, 0.038, 0.24), loc=(fx, -0.23, 0.55), material=m_metal, bevel=0.009))
        objs.append(box("BackBrace", (0.040, 0.045, 0.42), loc=(fx, 0.295, 0.74), rot=(tilt, 0, 0), material=m_metal, bevel=0.009))
        objs.append(box("FootPad", (0.07, 0.10, 0.025), loc=(fx, -0.265, 0.012), material=m_metal, bevel=0.006))
        objs.append(box("FootPadB", (0.07, 0.10, 0.025), loc=(fx, 0.335, 0.012), material=m_metal, bevel=0.006))
    o = join_objects("Bench", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "bench.fbx"), [o])


def build_deck_chair():
    clear()
    m_wood = M("WoodNatural", (0.46, 0.31, 0.17), rough=0.58)
    m_cream = M("CanopyCream", (0.92, 0.88, 0.76), rough=0.62)
    m_green = M("CanopyGreen", (0.12, 0.38, 0.30), rough=0.62)
    objs = []
    # side frames (A-frame silhouette in YZ plane): rails from front foot to back top
    W = 0.58
    for sx in (-1, 1):
        x = sx * W * 0.5
        objs.append(box_between("ChairRailL", (x, -0.52, 0.04), (x, -0.30, 0.46), 0.045, 0.035, m_wood, bevel=0.008))
        objs.append(box_between("ChairSeatRail", (x, -0.30, 0.46), (x, 0.22, 0.34), 0.05, 0.04, m_wood, bevel=0.008))
        objs.append(box_between("ChairBackRail", (x, 0.22, 0.34), (x, 0.52, 0.98), 0.05, 0.04, m_wood, bevel=0.008))
        objs.append(box_between("ChairLegRear", (x, 0.24, 0.33), (x, 0.02, 0.02), 0.045, 0.04, m_wood, bevel=0.008))
        objs.append(box_between("ChairLegFront", (x, -0.28, 0.45), (x, -0.44, 0.02), 0.045, 0.04, m_wood, bevel=0.008))
        objs.append(box("ChairArm", (0.075, 0.56, 0.03), loc=(x, -0.03, 0.60), rot=(math.radians(4), 0, 0), material=m_wood, bevel=0.01))
        objs.append(box("ChairArmPost", (0.035, 0.035, 0.22), loc=(x, -0.24, 0.50), material=m_wood, bevel=0.008))
    # striped canvas sling: seat section then back section
    n = 9
    for i in range(n):
        t = i / (n - 1.0)
        # seat part (0..0.55) + back part
        if t < 0.55:
            u = t / 0.55
            y = -0.30 + 0.52 * u; z = 0.47 - 0.13 * u + 0.012
            ang = math.atan2(-0.13, 0.52)
        else:
            u = (t - 0.55) / 0.45
            y = 0.22 + 0.29 * u; z = 0.35 + 0.62 * u + 0.012
            ang = math.atan2(0.62, 0.29)
        mat = m_cream if i % 2 == 0 else m_green
        objs.append(box("SlingStripe", (W * 0.86, 0.085, 0.014), loc=(0, y, z), rot=(-ang, 0, 0), material=mat))
    o = join_objects("DeckChair", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "deck_chair.fbx"), [o])


def build_birdbath():
    clear()
    m_stone = M("Stone", (0.38, 0.38, 0.36), rough=0.82)
    m_water = M("WaterStill", (0.55, 0.78, 0.86), rough=0.12)
    objs = []
    prof = [(0.30, 0.0), (0.30, 0.06), (0.16, 0.10), (0.11, 0.18), (0.085, 0.42), (0.075, 0.68), (0.10, 0.78), (0.22, 0.84), (0.36, 0.90), (0.38, 0.96), (0.34, 0.97), (0.30, 0.92), (0.0, 0.90)]
    base = lathe("BirdbathBowl", prof, segments=24, material=m_stone)
    objs.append(base)
    objs.append(cylinder("BirdbathWater", 0.30, 0.02, loc=(0, 0, 0.905), material=m_water, verts=24))
    o = join_objects("Birdbath", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "birdbath.fbx"), [o])


def build_rose_arch():
    clear()
    rnd = random.Random(11)
    m_white = M("PavilionWhite", (0.88, 0.86, 0.78), rough=0.55)
    m_leaf = M("LeafGreen", (0.13, 0.33, 0.09), rough=0.72)
    m_leaf2 = M("Stem", (0.17, 0.36, 0.12), rough=0.74)
    m_pink = M("PetalPink", (0.94, 0.52, 0.64), rough=0.5)
    m_cream = M("PetalCream", (0.96, 0.90, 0.80), rough=0.5)
    m_rose = M("PetalRose", (0.90, 0.34, 0.46), rough=0.5)
    objs = []
    W = 1.18      # half width
    D = 0.40      # half depth
    H = 2.25
    # 4 corner posts
    for sx in (-1, 1):
        for sy in (-1, 1):
            objs.append(box("ArchPost", (0.105, 0.105, H), loc=(sx * W, sy * D, H * 0.5), material=m_white, bevel=0.016))
            objs.append(box("ArchPostCap", (0.14, 0.14, 0.05), loc=(sx * W, sy * D, H + 0.02), material=m_white, bevel=0.015))
            objs.append(box("ArchPostBase", (0.15, 0.15, 0.16), loc=(sx * W, sy * D, 0.08), material=m_white, bevel=0.02))
    # top beams along Y connecting front/back posts
    for sx in (-1, 1):
        objs.append(box("ArchBeam", (0.09, D * 2 + 0.1, 0.085), loc=(sx * W, 0, H - 0.02), material=m_white, bevel=0.014))
    # side trellises (left/right): rails along Y + cross slats
    for sx in (-1, 1):
        x = sx * W
        for zz in (0.42, 1.02, 1.62):
            objs.append(box("ArchSideRail", (0.045, D * 2, 0.05), loc=(x, 0, zz), material=m_white, bevel=0.01))
        for k in range(5):
            yy = -D + (k + 0.5) * (2 * D / 5)
            objs.append(box("ArchSlat", (0.035, 0.035, H - 0.3), loc=(x, yy, H * 0.5 + 0.05), material=m_white, bevel=0.008))
        for k in range(4):
            zz = 0.42 + (k + 0.5) * 0.42
            objs.append(box("ArchSlatH", (0.035, D * 2 - 0.05, 0.035), loc=(x, 0, zz), material=m_white, bevel=0.008))
    # curved arch top: two arcs (front/back) made of segments + cross slats
    nseg = 10
    for sy in (-1, 1):
        prev = None
        for i in range(nseg + 1):
            a = math.pi * i / nseg
            p = Vector((math.cos(a) * (W + 0.02), sy * D, H + 0.06 + math.sin(a) * 0.92))
            if prev is not None:
                objs.append(box_between("ArchCurve", prev, p, 0.085, 0.08, m_white, bevel=0.012))
            prev = p
    for k in range(1, 9):
        a = math.pi * k / 9.0
        x = math.cos(a) * W
        z = H + 0.08 + math.sin(a) * 0.9
        objs.append(box("ArchCross", (0.055, D * 2, 0.045), loc=(x, 0, z), material=m_white, bevel=0.01))
    # climbing roses & foliage: clusters on posts and arch
    def rose(pos, R, mat, tiltv):
        for ring, (cnt, rad, sc) in enumerate(((4, R * 0.9, 0.68), (3, R * 0.52, 0.6))):
            for pi in range(cnt):
                pa = pi * math.tau / cnt + ring * 0.8 + rnd.uniform(-0.2, 0.2)
                p = (pos[0] + math.cos(pa) * rad * 0.55, pos[1] + math.sin(pa) * rad * 0.55, pos[2] + rnd.uniform(-0.02, 0.03) + (0.02 if ring == 0 else 0.035))
                objs.append(_sphere("ArchPetal", 0.5, p, mat, scale=(R * sc * 0.64, R * sc * 0.52, R * sc * 0.30), rot=(rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3), pa)))
        objs.append(_sphere("ArchRoseHeart", R * 0.26, (pos[0], pos[1], pos[2] + 0.045), mat, scale=(1, 1, 0.75)))

    def leaf(pos, size, mat):
        objs.append(_sphere("ArchLeaf", 0.5, pos, mat, scale=(size * rnd.uniform(0.8, 1.2), size * rnd.uniform(0.7, 1.1), size * rnd.uniform(0.5, 0.8)), rot=(rnd.uniform(0, 3), rnd.uniform(0, 3), rnd.uniform(0, 3)), seg=8, rings=5))

    mats = [m_pink, m_cream, m_rose]
    # foliage swags around arch & posts
    for k in range(64):
        a = rnd.uniform(0, math.pi)
        x = math.cos(a) * (W + 0.03) + rnd.uniform(-0.12, 0.12)
        z = H + 0.08 + math.sin(a) * 0.9 + rnd.uniform(-0.10, 0.06)
        leaf((x, rnd.uniform(-D, D) + rnd.uniform(-0.06, 0.06), z), rnd.uniform(0.16, 0.28), m_leaf if rnd.random() < 0.65 else m_leaf2)
    for sx in (-1, 1):
        for sy in (-1, 1):
            for k in range(16):
                zz = rnd.uniform(1.55, H + 0.25)
                leaf((sx * W + rnd.uniform(-0.12, 0.12), sy * D + rnd.uniform(-0.13, 0.13), zz), rnd.uniform(0.16, 0.26), m_leaf if rnd.random() < 0.6 else m_leaf2)
    # roses along the arch & climbing the posts
    for k in range(11):
        a = math.pi * (0.08 + 0.84 * k / 10.0)
        x = math.cos(a) * (W + 0.03) + rnd.uniform(-0.06, 0.06)
        z = H + 0.12 + math.sin(a) * 0.86 + rnd.uniform(-0.06, 0.05)
        rose((x, rnd.choice((-1, 1)) * rnd.uniform(0.12, D) , z), rnd.uniform(0.12, 0.17), mats[k % 3], 0)
    for sx in (-1, 1):
        for k in range(7):
            sy = rnd.choice((-1, 1))
            zz = 0.55 + k * 0.27 + rnd.uniform(-0.08, 0.08)
            rose((sx * (W + 0.02) + rnd.uniform(-0.05, 0.05), sy * (D + 0.01) + rnd.uniform(-0.04, 0.04), zz), rnd.uniform(0.13, 0.18), mats[(k + (0 if sx > 0 else 1)) % 3], 0)
    o = join_objects("RoseArch", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "rose_arch.fbx"), [o])


def build_parasol():
    clear()
    m_wood = M("WoodNatural", (0.46, 0.31, 0.17), rough=0.55)
    m_cream = M("CanopyCream", (0.90, 0.86, 0.74), rough=0.65)
    m_green = M("CanopyGreen", (0.12, 0.38, 0.30), rough=0.65)
    m_base = M("Stone", (0.38, 0.38, 0.36), rough=0.82)
    objs = []
    objs.append(cylinder("ParasolBase", 0.30, 0.11, loc=(0, 0, 0.055), material=m_base, verts=20, bevel=0.03))
    objs.append(cylinder("ParasolPole", 0.032, 2.42, loc=(0, 0, 1.24), material=m_wood, verts=12, bevel=0.008))
    n = 8
    r_eave, r_mid = 1.50, 0.78
    z_apex, z_mid, z_eave = 2.70, 2.46, 2.14
    for i in range(n):
        a0 = 2 * math.pi * i / n; a1 = 2 * math.pi * (i + 1) / n; am = (a0 + a1) * 0.5
        mat = m_green if i % 2 == 0 else m_cream
        apex = (0.0, 0.0, z_apex)
        m0 = (math.cos(a0) * r_mid, math.sin(a0) * r_mid, z_mid)
        m1 = (math.cos(a1) * r_mid, math.sin(a1) * r_mid, z_mid)
        e0 = (math.cos(a0) * r_eave, math.sin(a0) * r_eave, z_eave)
        e1 = (math.cos(a1) * r_eave, math.sin(a1) * r_eave, z_eave)
        # two rows: apex->mid (with slight belly via centre point) and mid->eave
        objs.append(mesh_obj_local("CanopyUpper", [apex, m0, m1], [(0, 1, 2)], mat))
        objs.append(mesh_obj_local("CanopyLower", [m0, e0, e1, m1], [(0, 1, 2, 3)], mat))
        # scalloped valance strips
        for k in range(2):
            f0 = k * 0.5; f1 = (k + 1) * 0.5
            aa0 = a0 + (a1 - a0) * f0; aa1 = a0 + (a1 - a0) * f1
            p0 = (math.cos(aa0) * r_eave, math.sin(aa0) * r_eave, z_eave)
            p1 = (math.cos(aa1) * r_eave, math.sin(aa1) * r_eave, z_eave)
            q1 = (math.cos(aa1) * r_eave * 1.005, math.sin(aa1) * r_eave * 1.005, z_eave - 0.16)
            q0 = (math.cos(aa0) * r_eave * 1.005, math.sin(aa0) * r_eave * 1.005, z_eave - 0.16)
            objs.append(mesh_obj_local("Valance", [p0, p1, q1, q0], [(0, 1, 2, 3)], m_green if i % 2 == 0 else m_cream))
        objs.append(cyl_between("Rib", (0, 0, z_apex - 0.07), Vector(e0), 0.016, m_wood, verts=8))
        objs.append(cyl_between("RibMid", (0, 0, z_apex - 0.07), Vector(m0), 0.012, m_wood, verts=8))
    objs.append(uv_sphere("ParasolFinial", 0.075, loc=(0, 0, z_apex + 0.05), material=m_wood, segments=12, rings=8))
    o = join_objects("Parasol", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "parasol.fbx"), [o])


def build_pavilion():
    clear()
    m_white = M("PavilionWhite", (0.88, 0.86, 0.78), rough=0.55)
    m_wood = M("WoodNatural", (0.45, 0.30, 0.16), rough=0.58)
    m_roof = M("RoofSlate", (0.18, 0.22, 0.20), rough=0.62, metallic=0.1)
    m_roof_l = M("RoofSlateLight", (0.25, 0.29, 0.26), rough=0.58)
    m_glass = M("LampGlass", (0.95, 0.88, 0.68), rough=0.25, emit=(1.0, 0.80, 0.50), emit_strength=0.9)
    m_metal = M("MetalDark", (0.07, 0.08, 0.075), metallic=0.55, rough=0.42)
    objs = []
    R = 2.35
    floor = cylinder("PavFloor", R + 0.28, 0.24, loc=(0, 0, 0.12), material=m_wood, verts=6, bevel=0.03)
    floor.rotation_euler = (0, 0, math.radians(30)); objs.append(floor)
    objs.append(box("PavStep", (2.6, 0.65, 0.12), loc=(0, 2.52, 0.06), material=m_wood, bevel=0.02))
    objs.append(box("PavStep2", (3.2, 0.40, 0.24), loc=(0, 2.88, 0.12), material=m_wood, bevel=0.02))
    post_pts = []
    for i in range(6):
        a = math.radians(60 * i + 30)
        x, y = math.cos(a) * (R - 0.14), math.sin(a) * (R - 0.14)
        post_pts.append((x, y))
        objs.append(cylinder("PavPost", 0.075, 2.80, loc=(x, y, 0.24 + 1.40), material=m_white, verts=12, bevel=0.012))
        objs.append(box("PavPostBase", (0.20, 0.20, 0.16), loc=(x, y, 0.31), material=m_white, bevel=0.02))
        objs.append(box("PavPostCap", (0.20, 0.20, 0.11), loc=(x, y, 3.02), material=m_white, bevel=0.02))
        # curved corner brackets
        for ang in (i * math.pi / 3 - 0.25, i * math.pi / 3 + 0.25):
            pass
    for i in range(6):
        p0 = Vector((post_pts[i][0], post_pts[i][1], 2.95))
        p1 = Vector((post_pts[(i + 1) % 6][0], post_pts[(i + 1) % 6][1], 2.95))
        objs.append(box_between("PavBeam", p0, p1, 0.15, 0.13, m_white, bevel=0.02))
        p0b = Vector((post_pts[i][0], post_pts[i][1], 2.76)); p1b = Vector((post_pts[(i + 1) % 6][0], post_pts[(i + 1) % 6][1], 2.76))
        objs.append(box_between("PavBeam2", p0b, p1b, 0.07, 0.06, m_white, bevel=0.012))
        # frieze balusters between the two beams
        for k in range(1, 6):
            f = k / 6.0
            x = p0.x + (p1.x - p0.x) * f; y = p0.y + (p1.y - p0.y) * f
            objs.append(box("PavFrieze", (0.035, 0.035, 0.19), loc=(x, y, 2.855), material=m_white, bevel=0.008))
    # railings (skip the two front edges around post at 90deg for the entrance)
    for i in range(6):
        if i in (0, 1): continue
        p0 = Vector((post_pts[i][0], post_pts[i][1], 0.24)); p1 = Vector((post_pts[(i + 1) % 6][0], post_pts[(i + 1) % 6][1], 0.24))
        for zz, th in ((0.60, 0.075), (1.02, 0.11)):
            objs.append(box_between("PavRail", Vector((p0.x, p0.y, zz)), Vector((p1.x, p1.y, zz)), th, 0.06, m_white, bevel=0.015))
        for k in range(1, 9):
            f = k / 9.0
            x = p0.x + (p1.x - p0.x) * f; y = p0.y + (p1.y - p0.y) * f
            objs.append(box("PavBaluster", (0.035, 0.035, 0.42), loc=(x, y, 0.815), material=m_white, bevel=0.008))
    # inner hexagonal bench
    for i in range(6):
        if i in (0, 1): continue
        p0 = Vector((post_pts[i][0] * 0.80, post_pts[i][1] * 0.80, 0.0)); p1 = Vector((post_pts[(i + 1) % 6][0] * 0.80, post_pts[(i + 1) % 6][1] * 0.80, 0.0))
        objs.append(box_between("PavBench", Vector((p0.x, p0.y, 0.50)), Vector((p1.x, p1.y, 0.50)), 0.42, 0.06, m_wood, bevel=0.015))

    def hex_roof(name, radius, eave_z, peak_z, material, thickness=0.10, inset=0.12):
        verts, faces = [], []
        n = 6
        for i in range(n):
            a = math.radians(60 * i + 30)
            verts.append((math.cos(a) * radius, math.sin(a) * radius, eave_z))
        for i in range(n):
            a = math.radians(60 * i + 30)
            verts.append((math.cos(a) * (radius - inset), math.sin(a) * (radius - inset), eave_z - thickness))
        apex = len(verts); verts.append((0, 0, peak_z))
        for i in range(n):
            j = (i + 1) % n
            faces.append((i, j, apex))
            faces.append((n + i, n + j, j, i))
            faces.append((n + j, n + i, apex))
        return mesh_obj_local(name, verts, faces, material)

    # three flared roof tiers with eave fascia
    objs.append(hex_roof("PavRoofLow", R + 0.95, 3.08, 3.52, m_roof))
    objs.append(hex_roof("PavRoofMid", R + 0.42, 3.50, 4.12, m_roof_l))
    objs.append(hex_roof("PavRoofTop", R - 0.18, 4.08, 4.72, m_roof))
    for i in range(6):
        a = math.radians(60 * i + 30)
        p0 = Vector((math.cos(a) * (R + 0.94), math.sin(a) * (R + 0.94), 3.09))
        objs.append(cyl_between("RoofRib", p0, Vector((0, 0, 3.55)), 0.04, m_roof_l, verts=8))
    # eave edge trim (white fascia)
    for i in range(6):
        a0 = math.radians(60 * i + 30); a1 = math.radians(60 * (i + 1) + 30)
        p0 = Vector((math.cos(a0) * (R + 0.95), math.sin(a0) * (R + 0.95), 3.03)); p1 = Vector((math.cos(a1) * (R + 0.95), math.sin(a1) * (R + 0.95), 3.03))
        objs.append(box_between("EaveTrim", p0, p1, 0.07, 0.10, m_white, bevel=0.012))
    objs.append(uv_sphere("Finial", 0.16, loc=(0, 0, 4.82), material=m_white, segments=16, rings=10))
    objs.append(cylinder("FinialSpike", 0.025, 0.34, loc=(0, 0, 5.02), material=m_metal, verts=8))
    # hanging lantern in centre
    objs.append(cylinder("PavLanternCord", 0.010, 0.45, loc=(0, 0, 2.82), material=m_metal, verts=6))
    objs.append(box("PavLanternGlass", (0.17, 0.17, 0.24), loc=(0, 0, 2.48), material=m_glass, bevel=0.02))
    objs.append(box("PavLanternTop", (0.22, 0.22, 0.045), loc=(0, 0, 2.62), material=m_metal, bevel=0.015))
    o = join_objects("Pavilion", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "pavilion.fbx"), [o])


def build_cabin():
    clear()
    m_wood_d = M("WoodDark", (0.24, 0.15, 0.085), rough=0.68)
    m_wood = M("WoodNatural", (0.46, 0.31, 0.17), rough=0.58)
    m_roof = M("RoofCabin", (0.34, 0.13, 0.10), rough=0.46, metallic=0.25)
    m_stone = M("Stone", (0.38, 0.38, 0.36), rough=0.82)
    m_glow = M("WindowGlow", (0.95, 0.74, 0.36), rough=0.4, emit=(1.0, 0.70, 0.32), emit_strength=1.9)
    m_trim = M("PavilionWhite", (0.88, 0.86, 0.78), rough=0.55)
    m_dark = M("MetalDark", (0.07, 0.08, 0.075), metallic=0.55, rough=0.42)
    m_petal = M("PetalPink", (0.94, 0.52, 0.64), rough=0.5)
    objs = []
    W, D, H = 5.2, 4.2, 2.7
    objs.append(box("CabinPlinth", (W + 0.3, D + 0.3, 0.45), loc=(0, 0, 0.225), material=m_stone, bevel=0.03))
    logs = 8
    for i in range(logs):
        z = 0.50 + i * 0.295
        objs.append(box("LogFront", (W, 0.18, 0.285), loc=(0, -D * 0.5, z), material=m_wood_d, bevel=0.075, segments=3))
        objs.append(box("LogBack", (W, 0.18, 0.285), loc=(0, D * 0.5, z), material=m_wood_d, bevel=0.075, segments=3))
        objs.append(box("LogL", (0.18, D, 0.285), loc=(-W * 0.5, 0, z), material=m_wood_d, bevel=0.075, segments=3))
        objs.append(box("LogR", (0.18, D, 0.285), loc=(W * 0.5, 0, z), material=m_wood_d, bevel=0.075, segments=3))
    # gable ends: triangular log-toned panels
    for sy in (-1, 1):
        y = sy * D * 0.5
        verts = [(-W * 0.5 + 0.1, y, H + 0.42), (W * 0.5 - 0.1, y, H + 0.42), (0, y, H + 2.05)]
        objs.append(mesh_obj_local("Gable", verts, [(0, 1, 2)], m_wood_d))
        # gable trim
        objs.append(box_between("GableTrimL", Vector((-W * 0.5 + 0.05, y * 1.03, H + 0.40)), Vector((0, y * 1.03, H + 2.08)), 0.10, 0.09, m_trim, bevel=0.015))
        objs.append(box_between("GableTrimR", Vector((W * 0.5 - 0.05, y * 1.03, H + 0.40)), Vector((0, y * 1.03, H + 2.08)), 0.10, 0.09, m_trim, bevel=0.015))
    ridge_z = H + 2.18
    eave_z = H + 0.30
    ov = 0.62
    slope_run = D * 0.5 + ov
    slope_rise = ridge_z - eave_z
    roof_len = W + 1.5
    slope_len = math.sqrt(slope_run ** 2 + slope_rise ** 2)
    ang = math.atan2(slope_rise, slope_run)
    for sy in (-1, 1):
        cy = sy * slope_run * 0.5
        cz = eave_z + slope_rise * 0.5 + 0.06
        objs.append(box("CabinRoof", (roof_len, slope_len + 0.12, 0.14), loc=(0, cy, cz), rot=(sy * ang, 0, 0), material=m_roof, bevel=0.03))
    objs.append(cyl_between("RidgeCap", (-roof_len * 0.5, 0, ridge_z + 0.09), (roof_len * 0.5, 0, ridge_z + 0.09), 0.11, m_roof, verts=12))
    # stone chimney
    chim_x, chim_y = -1.45, 0.55
    objs.append(box("Chimney", (0.72, 0.72, 2.2), loc=(chim_x, chim_y, ridge_z + 0.62), material=m_stone, bevel=0.04))
    objs.append(box("ChimneyCap", (0.92, 0.92, 0.14), loc=(chim_x, chim_y, ridge_z + 1.78), material=m_roof, bevel=0.03))
    objs.append(box("ChimneyCap2", (0.52, 0.52, 0.16), loc=(chim_x, chim_y, ridge_z + 1.92), material=m_stone, bevel=0.02))
    # front (-Y): door + windows + window boxes
    fy = -D * 0.5 - 0.10
    objs.append(box("DoorFrame", (1.12, 0.06, 2.10), loc=(0.55, fy + 0.02, 1.50), material=m_trim, bevel=0.02))
    objs.append(box("Door", (0.95, 0.09, 1.95), loc=(0.55, fy - 0.015, 1.45), material=m_wood_d, bevel=0.03))
    objs.append(box("DoorWindow", (0.42, 0.04, 0.40), loc=(0.55, fy - 0.06, 1.95), material=m_glow, bevel=0.01))
    objs.append(uv_sphere("DoorHandle", 0.035, loc=(0.88, fy - 0.07, 1.28), material=m_dark, segments=8, rings=6))
    for wx in (-1.75, -0.55):
        objs.append(box("WinFrame", (0.82, 0.07, 0.92), loc=(wx, fy + 0.01, 1.76), material=m_trim, bevel=0.025))
        objs.append(box("Window", (0.62, 0.06, 0.72), loc=(wx, fy - 0.02, 1.76), material=m_glow, bevel=0.01))
        objs.append(box("WinMuntinV", (0.045, 0.07, 0.74), loc=(wx, fy - 0.055, 1.76), material=m_trim))
        objs.append(box("WinMuntinH", (0.64, 0.07, 0.045), loc=(wx, fy - 0.055, 1.76), material=m_trim))
        objs.append(box("WinBox", (0.86, 0.20, 0.16), loc=(wx, fy - 0.14, 1.24), material=m_wood, bevel=0.02))
        for k in range(3):
            objs.append(uv_sphere("WinBloom", 0.085, loc=(wx - 0.26 + k * 0.26, fy - 0.16, 1.35), material=m_petal, segments=8, rings=6))
    # side window (+X gable wall faces the court)
    sx = W * 0.5 + 0.09
    objs.append(box("SideWinFrame", (0.07, 0.94, 0.92), loc=(sx, -0.55, 1.74), material=m_trim, bevel=0.025))
    objs.append(box("SideWindow", (0.06, 0.72, 0.70), loc=(sx + 0.03, -0.55, 1.74), material=m_glow, bevel=0.01))
    objs.append(box("SideMuntinV", (0.07, 0.045, 0.72), loc=(sx + 0.055, -0.55, 1.74), material=m_trim))
    objs.append(box("SideMuntinH", (0.07, 0.72, 0.045), loc=(sx + 0.055, -0.55, 1.74), material=m_trim))
    # covered porch on the front (-Y)
    py0 = -D * 0.5 - 0.15
    objs.append(box("PorchDeck", (3.6, 1.45, 0.16), loc=(0.0, py0 - 0.65, 0.47), material=m_wood, bevel=0.03))
    objs.append(box("PorchStep", (2.2, 0.42, 0.12), loc=(0.0, py0 - 1.52, 0.24), material=m_wood, bevel=0.025))
    for px in (-1.72, 1.72):
        objs.append(cylinder("PorchPost", 0.085, 2.20, loc=(px, py0 - 1.28, 1.22), material=m_wood_d, verts=12, bevel=0.02))
    # porch gable roof (two slanted slabs, ridge parallel to X at the house wall)
    pr = 2.62
    objs.append(box("PorchRoof", (4.1, 2.0, 0.12), loc=(0, py0 - 0.72, 2.44), rot=(math.radians(-15), 0, 0), material=m_roof, bevel=0.03))
    objs.append(box("PorchBeam", (3.75, 0.10, 0.14), loc=(0, py0 - 1.28, 2.28), material=m_wood_d, bevel=0.02))
    # porch railings
    for px in (-1.72, 1.72):
        objs.append(box("PorchRailTop", (0.07, 1.22, 0.07), loc=(px, py0 - 0.66, 1.05), material=m_wood, bevel=0.015))
        objs.append(box("PorchRailBot", (0.06, 1.22, 0.06), loc=(px, py0 - 0.66, 0.65), material=m_wood, bevel=0.015))
        for k in range(5):
            objs.append(box("PorchBaluster", (0.035, 0.035, 0.38), loc=(px, py0 - 1.18 + k * 0.26, 0.85), material=m_wood_d, bevel=0.008))
    # wall lantern by the door
    objs.append(box("WallLantern", (0.13, 0.13, 0.20), loc=(1.28, fy - 0.10, 1.95), material=m_glow, bevel=0.02))
    objs.append(box("WallLanternCap", (0.18, 0.18, 0.04), loc=(1.28, fy - 0.10, 2.08), material=m_dark, bevel=0.01))
    # firewood stack against the left wall (cosy detail)
    for r in range(3):
        for c in range(4 - r):
            objs.append(cylinder("LogPile", 0.075, 0.52, loc=(-W * 0.5 - 0.22, -1.2 + c * 0.155 + r * 0.078, 0.36 + r * 0.135), rot=(0, math.radians(90), 0), material=m_wood, verts=9))
    o = join_objects("Cabin", objs)
    origin_to_base(o, 0.0)
    anchor = add_empty("SmokeAnchor", (chim_x, chim_y, ridge_z + 2.12))
    export_fbx(os.path.join(MODEL_OUT, "cabin.fbx"), [o, anchor])


# ======================================================================
# FENCES / SIGN / LAMP / ROCKS / TUFTS / FIREWOOD
# ======================================================================
def build_fences():
    clear()
    m_wood = M("WoodNatural", (0.46, 0.31, 0.17), rough=0.58)
    m_dark = M("WoodDark", (0.24, 0.15, 0.085), rough=0.68)
    objs = []
    for sx in (-1, 1):
        objs.append(cylinder("FencePost", 0.075, 1.18, loc=(sx * 1.35, 0, 0.59), rot=(0.03 * sx, 0.04 * sx, 0), material=m_dark, verts=12, bevel=0.022))
        objs.append(cylinder("FencePostCap", 0.090, 0.06, loc=(sx * 1.35, 0, 1.19), material=m_wood, verts=12, bevel=0.02))
    for z in (0.44, 0.88):
        objs.append(cylinder("FenceRail", 0.048, 3.1, loc=(0, 0, z), rot=(0, math.radians(90), 0), material=m_wood, verts=10, bevel=0.014))
    o = join_objects("FenceRail", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "fence_rail.fbx"), [o])

    clear()
    m_white = M("FenceWhite", (0.90, 0.88, 0.80), rough=0.52)
    objs = []
    W = 3.0
    for sx in (-1, 1):
        objs.append(box("Post", (0.13, 0.13, 1.12), loc=(sx * (W * 0.5 - 0.07), 0, 0.56), material=m_white, bevel=0.025))
        objs.append(box("PostCap", (0.17, 0.17, 0.06), loc=(sx * (W * 0.5 - 0.07), 0, 1.15), material=m_white, bevel=0.03))
    for z in (0.30, 0.82):
        objs.append(box("PicketRail", (W - 0.2, 0.04, 0.075), loc=(0, -0.035, z), material=m_white, bevel=0.012))
    n = 25
    for i in range(n):
        x = -W * 0.5 + 0.20 + (W - 0.40) * i / (n - 1)
        h = 0.92 + 0.06 * ((i % 3) - 1) * 0.5
        objs.append(box("Picket", (0.085, 0.028, h), loc=(x, 0.0, 0.05 + h * 0.5), material=m_white, bevel=0.012, segments=2))
        w = 0.045; d = 0.018; z0 = 0.05 + h; zt = z0 + 0.085
        verts = [(x - w, -d, z0), (x + w, -d, z0), (x + w, d, z0), (x - w, d, z0), (x, 0, zt)]
        objs.append(mesh_obj_local("PicketTip", verts, [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (0, 3, 2, 1)], m_white))
    o = join_objects("FencePicket", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "fence_picket.fbx"), [o])


def build_signpost():
    clear()
    m_wood = M("WoodNatural", (0.44, 0.29, 0.16), rough=0.60)
    m_dark = M("WoodDark", (0.24, 0.15, 0.085), rough=0.68)
    m_board = M("SignBoard", (0.10, 0.25, 0.20), rough=0.5)
    objs = []
    for sx in (-1, 1):
        objs.append(cylinder("SignPost", 0.070, 2.30, loc=(sx * 0.68, 0, 1.15), rot=(0, 0.02 * sx, 0), material=m_wood, verts=12, bevel=0.02))
        objs.append(cylinder("SignPostCap", 0.090, 0.07, loc=(sx * 0.68, 0, 2.31), material=m_dark, verts=12, bevel=0.02))
        objs.append(cyl_between("SignBrace", (sx * 0.68, 0, 1.25), (sx * 0.32, 0, 1.82), 0.035, m_wood, verts=8))
    objs.append(box("SignBack", (1.76, 0.07, 0.58), loc=(0, 0.0, 1.86), material=m_wood, bevel=0.035, segments=3))
    for sy in (-1, 1):
        y = sy * 0.043
        w, h = 1.64, 0.50
        zc = 1.86
        if sy < 0:
            verts = [(-w / 2, y, zc - h / 2), (w / 2, y, zc - h / 2), (w / 2, y, zc + h / 2), (-w / 2, y, zc + h / 2)]
        else:
            verts = [(w / 2, y, zc - h / 2), (-w / 2, y, zc - h / 2), (-w / 2, y, zc + h / 2), (w / 2, y, zc + h / 2)]
        uv = [(0, 0), (1, 0), (1, 1), (0, 1)]
        q = mesh_obj_local("SignFace", verts, [(0, 1, 2, 3)], m_board)
        me = q.data
        if me.polygons[0].normal.y * sy < 0: me.flip_normals()
        uvl = me.uv_layers.new(name="UVMap")
        for poly in me.polygons:
            for li in poly.loop_indices: uvl.data[li].uv = uv[me.loops[li].vertex_index]
        objs.append(q)
    o = join_objects("Signpost", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "signpost.fbx"), [o])


def build_lamp_post():
    clear()
    rnd = random.Random(9)
    m_metal = M("MetalDark", (0.07, 0.08, 0.075), metallic=0.55, rough=0.42)
    m_glass = M("LampGlass", (0.95, 0.88, 0.68), rough=0.25, emit=(1.0, 0.80, 0.50), emit_strength=0.85)
    m_leaf = M("LeafGreen", (0.13, 0.33, 0.09), rough=0.72)
    m_leaf2 = M("Stem", (0.17, 0.36, 0.12), rough=0.74)
    m_pink = M("PetalPink", (0.94, 0.52, 0.64), rough=0.5)
    m_cream = M("PetalCream", (0.96, 0.90, 0.80), rough=0.5)
    m_rose = M("PetalRose", (0.90, 0.34, 0.46), rough=0.5)
    m_wick = M("WoodDark", (0.24, 0.15, 0.085), rough=0.68)
    objs = []
    objs.append(cylinder("LampBase", 0.16, 0.12, loc=(0, 0, 0.06), material=m_metal, verts=16, bevel=0.025))
    objs.append(cylinder("LampBase2", 0.11, 0.22, loc=(0, 0, 0.22), material=m_metal, verts=16, bevel=0.025))
    objs.append(cylinder("LampPole", 0.045, 2.15, loc=(0, 0, 1.38), material=m_metal, verts=14, bevel=0.01))
    objs.append(cylinder("LampCollar", 0.075, 0.08, loc=(0, 0, 2.44), material=m_metal, verts=14, bevel=0.02))
    objs.append(box("LanternBottom", (0.28, 0.28, 0.045), loc=(0, 0, 2.50), material=m_metal, bevel=0.02))
    objs.append(box("LanternGlass", (0.21, 0.21, 0.34), loc=(0, 0, 2.69), material=m_glass, bevel=0.015))
    for sx in (-1, 1):
        for sy in (-1, 1):
            objs.append(box("LanternRib", (0.032, 0.032, 0.37), loc=(sx * 0.13, sy * 0.13, 2.69), material=m_metal, bevel=0.008))
    w = 0.20; z0 = 2.88
    verts = [(-w, -w, z0), (w, -w, z0), (w, w, z0), (-w, w, z0), (0, 0, z0 + 0.20)]
    objs.append(mesh_obj_local("LanternCap", verts, [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (0, 3, 2, 1)], m_metal))
    objs.append(uv_sphere("LanternFinial", 0.05, loc=(0, 0, 3.11), material=m_metal, segments=10, rings=6))
    # hanging flower baskets on scroll arms (either side)
    mats = [m_pink, m_cream, m_rose]
    for sx in (-1, 1):
        bx, top_z = sx * 0.46, 2.26
        objs.append(cyl_between("BasketArm", (0, 0, 2.16), (bx, 0, top_z), 0.024, m_metal, verts=8))
        objs.append(cyl_between("BasketStay", (0, 0, 1.96), (sx * 0.30, 0, top_z - 0.06), 0.017, m_metal, verts=8))
        objs.append(cyl_between("BasketHook", (bx, 0, top_z), (bx, 0, top_z - 0.14), 0.014, m_metal, verts=6))
        # wicker bowl (flattened sphere) + rim
        objs.append(_sphere("BasketBowl", 0.5, (bx, 0, top_z - 0.22), m_wick, scale=(0.36, 0.36, 0.24), seg=14, rings=8))
        objs.append(cylinder("BasketRim", 0.185, 0.035, loc=(bx, 0, top_z - 0.155), material=m_wick, verts=16, bevel=0.01))
        # lush dome of foliage over the rim + trailing sprays
        for k in range(15):
            a = k * 2.39996
            rr = 0.155 * ((k * 0.41) % 1.0) ** 0.6
            zz = top_z - 0.14 + 0.10 * (1.0 - rr / 0.16) + rnd.uniform(-0.01, 0.02)
            sz = rnd.uniform(0.16, 0.24)
            objs.append(_sphere("BasketLeaf", 0.5, (bx + math.cos(a) * rr, math.sin(a) * rr, zz), m_leaf if k % 3 else m_leaf2,
                                scale=(sz * 1.15, sz, sz * 0.85), rot=(rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3), a), seg=8, rings=5))
        for k in range(10):
            a = k * 1.31 + 0.35
            rr = 0.115 + 0.055 * (k % 2)
            objs.append(uv_sphere("BasketBloom", 0.072, loc=(bx + math.cos(a) * rr, math.sin(a) * rr, top_z - 0.07 + 0.05 * ((k * 3) % 2)), material=mats[k % 3], segments=8, rings=6))
        for k in range(4):
            a = k * 1.57 + 0.3 * sx
            p0 = (bx + math.cos(a) * 0.15, math.sin(a) * 0.15, top_z - 0.20)
            p1 = (bx + math.cos(a) * 0.21, math.sin(a) * 0.21, top_z - 0.38)
            p2 = (bx + math.cos(a) * 0.19, math.sin(a) * 0.19, top_z - 0.56)
            objs.append(cyl_between("BasketTrail1", p0, p1, 0.016, m_leaf, verts=6))
            objs.append(cyl_between("BasketTrail2", p1, p2, 0.012, m_leaf2, verts=6))
            objs.append(_sphere("TrailLeaf", 0.5, ((p1[0] + p2[0]) * 0.5, (p1[1] + p2[1]) * 0.5, (p1[2] + p2[2]) * 0.5), m_leaf, scale=(0.09, 0.075, 0.14)))
            objs.append(uv_sphere("TrailBloom", 0.052, loc=p2, material=mats[(k + 1) % 3], segments=6, rings=5))
    o = join_objects("LampPost", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "lamp_post.fbx"), [o])


def build_rocks():
    clear()
    m_rock = M("Rock", (0.42, 0.42, 0.40), rough=0.85)
    rnd = random.Random(4)
    objs = []
    for (x, y, s, seed) in [(-0.55, 0.05, 0.62, 1), (0.45, -0.12, 0.46, 2), (0.15, 0.42, 0.30, 3), (-0.2, -0.42, 0.24, 4)]:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.5, location=(x, y, s * 0.30))
        o = bpy.context.active_object; o.name = "Rock"
        o.scale = (s * 1.30, s * 0.98, s * 0.78)
        bpy.ops.object.transform_apply(scale=True)
        r = random.Random(seed)
        for v in o.data.vertices:
            n = Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1)))
            v.co += n * (0.10 * s) + Vector((0, 0, 0.05 * s if v.co.z > 0 else 0.0))
            # flatten bottom slightly
            if v.co.z < 0.02 * s: v.co.z = 0.02 * s + r.uniform(-0.02, 0.02) * s
        o.data.update()
        set_material(o, m_rock)
        for p in o.data.polygons: p.use_smooth = False
        objs.append(o)
    for o in objs:
        me = o.data
        if not me.uv_layers: me.uv_layers.new(name="UVMap")
        uv = me.uv_layers.active.data
        for poly in me.polygons:
            for li in poly.loop_indices:
                v = me.vertices[me.loops[li].vertex_index].co
                uv[li].uv = (v.x * 0.9 + v.z * 0.25, v.y * 0.9 + v.z * 0.3)
    o = join_objects("Rocks", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "rocks.fbx"), [o])


def build_grass_tuft():
    clear()
    m = M("GrassBlade", (0.30, 0.46, 0.14), rough=0.7)
    rnd = random.Random(5)
    verts, faces = [], []
    def blade(base, out_dir, h, w, bend, side):
        prev = None
        segs = 4
        idx0 = len(verts)
        for si in range(segs + 1):
            t = si / segs
            p = base + out_dir * (bend * t * t * h) + Vector((0, 0, h * t))
            ww = w * (1.0 - 0.88 * t)
            l = p - side * ww; r = p + side * ww
            if prev is not None:
                k = len(verts)
                verts.extend([tuple(prev[0]), tuple(prev[1]), tuple(r), tuple(l)])
                faces.append((k, k + 1, k + 2, k + 3))
            prev = (l, r)
    for i in range(44):
        a = rnd.uniform(0, math.tau); rr = rnd.uniform(0.0, 0.24) ** 0.85 * 0.22
        base = Vector((math.cos(a) * rr, math.sin(a) * rr, 0.0))
        oa = a + rnd.uniform(-0.6, 0.6)
        out_dir = Vector((math.cos(oa), math.sin(oa), 0.0)).normalized()
        side = Vector((-out_dir.y, out_dir.x, 0))
        h = rnd.uniform(0.36, 0.98) * (1.0 - 0.25 * rr / 0.22)
        w = rnd.uniform(0.020, 0.040)
        blade(base, out_dir, h, w, rnd.uniform(0.16, 0.55), side)
    me = bpy.data.meshes.new("GrassTuft")
    me.from_pydata(verts, [], faces)
    me.update()
    o = link(bpy.data.objects.new("GrassTuft", me))
    set_material(o, m)
    if not me.uv_layers: me.uv_layers.new(name="UVMap")
    for p in me.polygons: p.use_smooth = True
    export_fbx(os.path.join(MODEL_OUT, "grass_tuft.fbx"), [o])


def build_firewood():
    clear()
    m_log = M("BarkBirch", (0.62, 0.55, 0.45), rough=0.8)
    m_bark = M("BarkOak", (0.28, 0.21, 0.15), rough=0.85)
    m_wood = M("WoodNatural", (0.76, 0.60, 0.40), rough=0.62)
    objs = []
    # chopping block with an axe
    objs.append(cylinder("ChopBlock", 0.34, 0.46, loc=(0.55, -0.15, 0.23), material=m_bark, verts=18, bevel=0.03))
    for r in range(3):
        for c in range(4 - r):
            x = -0.42 + c * 0.165 + r * 0.082
            z = 0.155 + r * 0.148
            objs.append(cylinder("FireLog", 0.082, 0.56, loc=(x, 0.10, z), rot=(0, math.radians(90), 0), material=m_log, verts=12, bevel=0.014))
    # a couple of loose logs
    objs.append(cylinder("FireLogLoose", 0.08, 0.55, loc=(0.15, -0.52, 0.08), rot=(0, math.radians(90), 0.18), material=m_log, verts=12, bevel=0.014))
    o = join_objects("Firewood", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "firewood.fbx"), [o])


# ======================================================================
# BEACH HUT, SAILBOATS, LIGHTHOUSE
# ======================================================================
def build_beach_hut():
    clear()
    m_cream = M("BeachHutCream", (0.92, 0.88, 0.78), rough=0.55)
    m_coral = M("BeachHutCoral", (0.86, 0.34, 0.28), rough=0.5)
    m_teal = M("BeachHutTeal", (0.16, 0.48, 0.52), rough=0.5)
    m_roof = M("RoofSlate", (0.18, 0.22, 0.24), rough=0.55, metallic=0.15)
    m_white = M("PavilionWhite", (0.88, 0.86, 0.78), rough=0.55)
    m_wood = M("WoodNatural", (0.46, 0.31, 0.17), rough=0.6)
    m_glow = M("WindowGlow", (0.95, 0.74, 0.36), rough=0.4, emit=(1.0, 0.70, 0.32), emit_strength=1.1)
    objs = []
    W, D, H = 2.3, 1.9, 2.15
    # raised timber deck / stilts
    for sx in (-1, 1):
        for sy in (-1, 1):
            objs.append(box("HutStilt", (0.14, 0.14, 0.34), loc=(sx * (W * 0.5 - 0.12), sy * (D * 0.5 - 0.12), 0.17), material=m_wood, bevel=0.02))
    objs.append(box("HutDeck", (W + 0.34, D + 0.44, 0.10), loc=(0, -0.10, 0.36), material=m_wood, bevel=0.025))
    # walls
    objs.append(box("HutBody", (W, D, H), loc=(0, 0, 0.41 + H * 0.5), material=m_cream, bevel=0.02))
    # corner boards
    for sx in (-1, 1):
        for sy in (-1, 1):
            objs.append(box("HutCorner", (0.09, 0.09, H), loc=(sx * W * 0.5, sy * D * 0.5, 0.41 + H * 0.5), material=m_white, bevel=0.012))
    # painted candy stripes wrapping the walls (classic Cornish beach hut)
    fy = -D * 0.5 - 0.02
    for k in range(4):
        sx = -W * 0.5 + 0.30 + k * 0.62
        if abs(sx + 0.35) < 0.52: continue
        objs.append(box("HutStripeF", (0.24, 0.035, H - 0.10), loc=(sx, fy, 0.41 + H * 0.5), material=m_coral, bevel=0.01))
    for sx in (-1, 1):
        for k in range(3):
            yy = -D * 0.5 + 0.36 + k * 0.60
            objs.append(box("HutStripeS", (0.035, 0.24, H - 0.10), loc=(sx * (W * 0.5 + 0.02), yy, 0.41 + H * 0.5), material=m_coral, bevel=0.01))
    # striped door on front (-Y)
    objs.append(box("HutDoor", (0.92, 0.05, 1.72), loc=(-0.35, fy - 0.02, 0.41 + 0.86), material=m_teal, bevel=0.015))
    for k in range(3):
        objs.append(box("HutDoorStripe", (0.085, 0.06, 1.68), loc=(-0.675 + k * 0.325, fy - 0.03, 0.41 + 0.86), material=m_cream))
    objs.append(box("HutDoorFrame", (1.06, 0.04, 0.08), loc=(-0.35, fy - 0.03, 0.41 + 1.74), material=m_white, bevel=0.015))
    # teal plinth strip
    objs.append(box("HutSkirtFront", (W + 0.04, 0.05, 0.20), loc=(0, fy - 0.01, 0.41 + 0.10), material=m_teal, bevel=0.012))
    # window with teal shutters on the right
    objs.append(box("HutWinFrame", (0.72, 0.05, 0.70), loc=(0.52, fy, 1.55), material=m_white, bevel=0.02))
    objs.append(box("HutWindow", (0.54, 0.05, 0.52), loc=(0.52, fy - 0.02, 1.55), material=m_glow, bevel=0.01))
    objs.append(box("HutShutterL", (0.20, 0.04, 0.66), loc=(0.08, fy - 0.03, 1.55), material=m_teal, bevel=0.012))
    objs.append(box("HutShutterR", (0.20, 0.04, 0.66), loc=(0.96, fy - 0.03, 1.55), material=m_teal, bevel=0.012))
    # mono-pitch roof sloping toward the front
    rw = W + 0.42; rd = D + 0.62
    objs.append(box("HutRoof", (rw, rd, 0.11), loc=(0, -0.06, 0.41 + H + 0.16), rot=(math.radians(9.0), 0, 0), material=m_roof, bevel=0.03))
    objs.append(box("HutFascia", (rw, 0.07, 0.12), loc=(0, -rd * 0.5 - 0.06, 0.41 + H + 0.04), material=m_white, bevel=0.015))
    # little sign above the door
    objs.append(box("HutSign", (0.86, 0.05, 0.19), loc=(-0.35, fy - 0.02, 0.41 + H - 0.10), material=m_teal, bevel=0.03))
    o = join_objects("BeachHut", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "beach_hut.fbx"), [o])


def _grid_mesh(name, pts, material, uv_scale=(1, 1)):
    """pts: dict/2D list [iv][iu] -> Vector. builds quad grid with UVs."""
    nv = len(pts); nu = len(pts[0])
    verts, uvs, faces = [], [], []
    for iv in range(nv):
        for iu in range(nu):
            verts.append(tuple(pts[iv][iu]))
            uvs.append((iu / (nu - 1.0) * uv_scale[0], iv / (nv - 1.0) * uv_scale[1]))
    for iv in range(nv - 1):
        for iu in range(nu - 1):
            a = iv * nu + iu; b = a + 1; c = a + nu; d = c + 1
            faces.append((a, b, d, c))
    return mesh_obj_local(name, verts, faces, material, uvs=uvs)


def build_sailboat(fname, hull_mat_name, hull_rgb, stripe_mat_name, stripe_rgb, main_sail_mat, jib_mat, seed=1, cabin_name="BoatCabin"):
    clear()
    m_hull = M(hull_mat_name, hull_rgb, rough=0.38)
    m_stripe = M(stripe_mat_name, stripe_rgb, rough=0.4)
    m_deck = M("DeckWood", (0.62, 0.45, 0.26), rough=0.55)
    m_cabin = M(cabin_name, (0.90, 0.88, 0.82), rough=0.42)
    m_mast = M("MastWood", (0.62, 0.56, 0.48), rough=0.4, metallic=0.2)
    m_metal = M("MetalDark", (0.07, 0.08, 0.075), metallic=0.55, rough=0.42)
    m_sail = M(main_sail_mat, (0.95, 0.93, 0.86), rough=0.65)
    m_jib = M(jib_mat, (0.93, 0.93, 0.90), rough=0.65)
    m_flag = M("FlagRed", (0.80, 0.16, 0.12), rough=0.6)
    rnd = random.Random(seed)
    objs = []
    # ---- lofted hull: stations along X (bow at +X)
    stations = [(-3.05, 0.50, 0.54), (-2.55, 0.80, 0.50), (-1.5, 0.95, 0.46), (-0.2, 1.0, 0.44), (1.0, 0.90, 0.45), (2.1, 0.62, 0.50), (2.80, 0.26, 0.56), (3.15, 0.03, 0.62)]
    sec_pts = 8
    verts, faces = [], []
    for (x, b, sheer) in stations:
        beam = max(b, 0.03)
        section = [
            (-beam, 0.0, sheer), (-beam * 0.97, 0.0, 0.20), (-beam * 0.72, 0.0, -0.28), (-beam * 0.30, 0.0, -0.56),
            (beam * 0.30, 0.0, -0.56), (beam * 0.72, 0.0, -0.28), (beam * 0.97, 0.0, 0.20), (beam, 0.0, sheer)]
        verts.extend(section)
    ns = len(stations)
    for si in range(ns - 1):
        for k in range(sec_pts - 1):
            a = si * sec_pts + k; b = a + 1; c = (si + 1) * sec_pts + k; d = c + 1
            faces.append((a, b, d, c))
    # transom (stern cap) + bow deck closing
    faces.append(tuple(range(0, sec_pts)))
    faces.append(tuple(reversed(range((ns - 1) * sec_pts, ns * sec_pts))))
    hull = mesh_obj_local("Hull", verts, faces, m_hull)
    objs.append(hull)
    # ---- boot stripe ribbon (both sides) just above the waterline
    for side in (-1, 1):
        v2, f2 = [], []
        for si, (x, b, sheer) in enumerate(stations):
            beam = max(b, 0.03)
            # hull half-width at z=0.12 and z=-0.04 (approximate interpolation between sheer and lower points)
            w_hi = beam * 0.985; w_lo = beam * 0.93
            v2.append((x, side * (w_hi + 0.018), 0.14)); v2.append((x, side * (w_lo + 0.022), -0.05))
        for si in range(ns - 1):
            a = si * 2; b = a + 1; c = a + 2; d = a + 3
            f2.append((a, c, d, b) if side < 0 else (a, b, d, c))
        objs.append(mesh_obj_local("BootStripe", v2, f2, m_stripe))
    # ---- deck (slightly inset, follows sheer line)
    dv, df = [], []
    for si, (x, b, sheer) in enumerate(stations):
        beam = max(b, 0.03) * 0.92
        dv.append((x, -beam, sheer - 0.035)); dv.append((x, beam, sheer - 0.035))
    for si in range(ns - 1):
        a = si * 2; b = a + 1; c = a + 2; d = a + 3
        df.append((a, b, d, c))
    # orient so the deck faces up
    deck = mesh_obj_local("Deck", dv, df, m_deck)
    if deck.data.polygons[0].normal.z < 0: deck.data.flip_normals()
    objs.append(deck)
    # low cabin / coachroof
    objs.append(box("Coachroof", (1.95, 1.05, 0.42), loc=(-0.55, 0, 0.72), material=m_cabin, bevel=0.16, segments=3))
    objs.append(box("CoachStripe", (1.97, 1.07, 0.055), loc=(-0.55, 0, 0.86), material=m_stripe, bevel=0.02))
    for sx in (-1.15, 0.05):
        for sy in (-1, 1):
            objs.append(_sphere("Porthole", 0.5, (sx, sy * 0.53, 0.74), m_metal, scale=(0.20 * 1.0, 0.03, 0.085), seg=10, rings=5))
    # cockpit coaming at stern
    objs.append(box("Cockpit", (1.1, 1.10, 0.22), loc=(-2.05, 0, 0.62), material=m_cabin, bevel=0.07, segments=2))
    # mast, boom, spreaders
    mast_x, mast_y = 0.42, 0.0
    mast_base, mast_top = 0.62, 8.55
    objs.append(cylinder("Mast", 0.072, mast_top - mast_base, loc=(mast_x, mast_y, (mast_base + mast_top) * 0.5), material=m_mast, verts=12, bevel=0.01))
    objs.append(cylinder("MastCollar", 0.10, 0.10, loc=(mast_x, mast_y, 0.98), material=m_metal, verts=12))
    boom_z = 1.72
    objs.append(cyl_between("Boom", (mast_x, 0, boom_z), (-2.48, 0.06, boom_z + 0.06), 0.052, m_mast, verts=10))
    objs.append(cyl_between("Spreader", (mast_x, -0.52, 4.72), (mast_x, 0.52, 4.72), 0.030, m_metal, verts=8))
    objs.append(cyl_between("Forestay", (mast_x, 0, 8.2), (3.05, 0, 0.66), 0.014, m_metal, verts=6))
    objs.append(cyl_between("Backstay", (mast_x, 0, 8.2), (-3.0, 0, 0.60), 0.012, m_metal, verts=6))
    # ---- mainsail: curved grid (roach leech, belly)
    nu, nv = 7, 9
    span = mast_top - 0.35 - boom_z
    sail_pts = []
    for iv in range(nv):
        v = iv / (nv - 1.0)
        row = []
        for iu in range(nu):
            u = iu / (nu - 1.0)
            x_leech = -2.42 - 0.10 * math.sin(v * math.pi)
            x = x_leech + (mast_x - 0.05 - x_leech) * u
            z_foot = boom_z + 0.10 + 0.34 * v * (1.0 - u) ** 1.4
            z = z_foot + v * span * u ** 0.92
            y = 0.05 + 0.42 * math.sin(math.pi * min(1.0, u * 0.96 + 0.02)) * math.sin(math.pi * (0.10 + 0.82 * v)) + 0.10 * u * (1.0 - u)
            row.append(Vector((x, y, z)))
        sail_pts.append(row)
    objs.append(_grid_mesh("MainSail", sail_pts, m_sail, uv_scale=(1.0, 2.2)))
    # ---- jib: triangular curved grid from mast top to bow
    jn = 6
    jib_pts = []
    top = Vector((mast_x + 0.05, 0.0, 7.95)); tack = Vector((0.72, 0.0, 1.42)); bow = Vector((3.02, 0.0, 0.70))
    for iv in range(jn):
        v = iv / (jn - 1.0)
        l = tack.lerp(top, v)   # luff (mast side)
        r = tack.lerp(bow, v)   # foot/leech side
        row = []
        for iu in range(jn):
            u = iu / (jn - 1.0)
            p = l.lerp(r, u)
            bulge = math.sin(math.pi * u) * math.sin(math.pi * (0.08 + 0.84 * v)) * 0.34 * (1.0 - 0.35 * v)
            p = Vector((p.x, -0.08 - bulge - 2.4 * 0.0, p.z - 0.25 * math.sin(math.pi * u) * (0.4 + 0.6 * v)))
            row.append(p)
        jib_pts.append(row)
    objs.append(_grid_mesh("JibSail", jib_pts, m_jib, uv_scale=(1.0, 1.8)))
    # pennant flag at masthead
    objs.append(box("Pennant", (0.62, 0.025, 0.14), loc=(mast_x - 0.30, 0.0, mast_top - 0.16), rot=(0, math.radians(8), 0), material=m_flag))
    o = join_objects("Sailboat", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, fname), [o])


def build_lighthouse():
    clear()
    m_white = M("LighthouseWhite", (0.92, 0.91, 0.87), rough=0.62)
    m_red = M("LighthouseRed", (0.72, 0.18, 0.14), rough=0.6)
    m_roof = M("RoofSlate", (0.18, 0.22, 0.20), rough=0.62, metallic=0.1)
    m_glass = M("LampGlass", (0.95, 0.88, 0.68), rough=0.25, emit=(1.0, 0.80, 0.50), emit_strength=1.2)
    m_metal = M("MetalDark", (0.07, 0.08, 0.075), metallic=0.55, rough=0.42)
    m_stone = M("Stone", (0.38, 0.38, 0.36), rough=0.82)
    m_dark = M("FlowerCenterDark", (0.07, 0.06, 0.08), rough=0.6)
    m_glow = M("WindowGlow", (0.95, 0.74, 0.36), rough=0.4, emit=(1.0, 0.70, 0.32), emit_strength=1.8)
    objs = []

    def tower_section(z0, z1, r0, r1, material, seg=32):
        verts, faces = [], []
        for (z, r) in ((z0, r0), (z1, r1)):
            for i in range(seg):
                a = 2 * math.pi * i / seg
                verts.append((math.cos(a) * r, math.sin(a) * r, z))
        for i in range(seg):
            j = (i + 1) % seg
            faces.append((i, j, seg + j, seg + i))
        return mesh_obj_local("Tower", verts, faces, material)

    # stone plinth + tapering painted tower with three red bands
    objs.append(cylinder("LhPlinth", 2.25, 0.85, loc=(0, 0, 0.42), material=m_stone, verts=32, bevel=0.06))
    secs = [(0.80, 2.9, 1.78, 1.58, m_white), (2.9, 4.45, 1.58, 1.43, m_red), (4.45, 6.55, 1.43, 1.27, m_white),
            (6.55, 7.95, 1.27, 1.15, m_red), (7.95, 9.35, 1.15, 1.05, m_white), (9.35, 10.45, 1.05, 0.97, m_red), (10.45, 11.7, 0.97, 0.90, m_white)]
    for (z0, z1, r0, r1, mt) in secs:
        objs.append(tower_section(z0, z1, r0, r1, mt))
    # gallery ring + railing
    objs.append(cylinder("Gallery", 1.36, 0.22, loc=(0, 0, 11.78), material=m_metal, verts=32, bevel=0.045))
    for i in range(16):
        a = 2 * math.pi * i / 16
        objs.append(cylinder("RailPost", 0.035, 0.80, loc=(math.cos(a) * 1.26, math.sin(a) * 1.26, 12.26), material=m_metal, verts=8))
    objs.append(cylinder("RailTop", 1.30, 0.055, loc=(0, 0, 12.66), material=m_metal, verts=32))
    # lantern room
    objs.append(cylinder("LanternBase", 0.95, 0.18, loc=(0, 0, 11.96), material=m_white, verts=24, bevel=0.03))
    objs.append(cylinder("LanternGlass", 0.74, 1.45, loc=(0, 0, 12.74), material=m_glass, verts=20))
    for i in range(8):
        a = 2 * math.pi * i / 8
        objs.append(cylinder("LanternBar", 0.048, 1.5, loc=(math.cos(a) * 0.77, math.sin(a) * 0.77, 12.74), material=m_metal, verts=8))
    # dome cap (lathe)
    dome_prof = [(0.98, 13.46), (0.86, 13.68), (0.58, 13.92), (0.24, 14.10), (0.0, 14.16)]
    objs.append(lathe("LanternRoof", dome_prof, segments=24, material=m_red))
    objs.append(uv_sphere("LighthouseFinial", 0.17, loc=(0, 0, 14.30), material=m_metal, segments=12, rings=8))
    objs.append(cylinder("FinialRod", 0.025, 0.42, loc=(0, 0, 14.55), material=m_metal, verts=8))
    # tower door + little windows facing -Y
    fy = -1.62
    objs.append(box("LhDoorFrame", (0.78, 0.14, 1.44), loc=(0, fy - 0.02, 1.62), material=m_white, bevel=0.05))
    objs.append(box("LhDoor", (0.58, 0.12, 1.26), loc=(0, fy - 0.07, 1.58), material=m_metal, bevel=0.04))
    for (zz, wx, yy) in ((4.2, 0.22, -1.44), (6.85, -0.16, -1.22), (9.6, 0.14, -1.02)):
        objs.append(box("LhWin", (0.26, 0.14, 0.46), loc=(wx, yy, zz), rot=(math.radians(-4), 0, 0), material=m_dark, bevel=0.04))
        objs.append(box("LhWinGlow", (0.20, 0.12, 0.36), loc=(wx, yy - 0.03, zz), rot=(math.radians(-4), 0, 0), material=m_glow, bevel=0.03))
    # ---- keeper's cottage attached on the +X side (visible from the court)
    cx, cy = 3.35, 0.25
    cw, cd, ch = 3.7, 2.9, 1.95
    objs.append(box("CottagePlinth", (cw + 0.25, cd + 0.25, 0.5), loc=(cx, cy, 0.25), material=m_stone, bevel=0.04))
    objs.append(box("CottageWalls", (cw, cd, ch), loc=(cx, cy, 0.48 + ch * 0.5), material=m_white, bevel=0.05, segments=2))
    # gabled roof, ridge along X
    ridge_z = 0.48 + ch + 1.05
    eave_z = 0.48 + ch - 0.05
    ov = 0.36
    run = cd * 0.5 + ov
    rise = ridge_z - eave_z
    slen = math.sqrt(run * run + rise * rise)
    ang = math.atan2(rise, run)
    for sy in (-1, 1):
        objs.append(box("CottageRoof", (cw + 0.75, slen + 0.08, 0.12), loc=(cx, cy + sy * run * 0.5, eave_z + rise * 0.5 + 0.05), rot=(sy * ang, 0, 0), material=m_roof, bevel=0.03))
    # gable ends (triangles at ±X)
    for sx in (-1, 1):
        gx = cx + sx * (cw * 0.5 + 0.01)
        objs.append(mesh_obj_local("CottageGable", [(gx, cy - cd * 0.5, 0.48 + ch), (gx, cy + cd * 0.5, 0.48 + ch), (gx, cy, ridge_z - 0.02)], [(0, 1, 2)], m_white))
    # chimney
    objs.append(box("CottageChimney", (0.46, 0.46, 1.25), loc=(cx - 1.05, cy + 0.35, ridge_z + 0.3), material=m_stone, bevel=0.03))
    # cottage windows (glowing) & door on the front -Y face
    fy2 = cy - cd * 0.5 - 0.035
    objs.append(box("CotDoor", (0.66, 0.08, 1.28), loc=(cx + 0.95, fy2, 0.5 + 0.64), material=m_red, bevel=0.03))
    for wx in (cx - 1.1, cx - 0.05):
        objs.append(box("CotWinFrame", (0.74, 0.07, 0.80), loc=(wx, fy2 + 0.01, 1.58), material=m_white, bevel=0.03))
        objs.append(box("CotWindow", (0.56, 0.07, 0.62), loc=(wx, fy2 - 0.01, 1.58), material=m_glow, bevel=0.01))
        objs.append(box("CotMuntinV", (0.045, 0.08, 0.64), loc=(wx, fy2 - 0.03, 1.58), material=m_white))
        objs.append(box("CotMuntinH", (0.58, 0.08, 0.045), loc=(wx, fy2 - 0.03, 1.58), material=m_white))
    # window on the -X wall facing the tower/court
    objs.append(box("CotSideWinF", (0.07, 0.80, 0.84), loc=(cx - cw * 0.5 - 0.01, cy - 0.35, 1.6), material=m_white, bevel=0.03))
    objs.append(box("CotSideWin", (0.07, 0.60, 0.62), loc=(cx - cw * 0.5 - 0.03, cy - 0.35, 1.6), material=m_glow, bevel=0.01))
    o = join_objects("Lighthouse", objs)
    origin_to_base(o, 0.0)
    export_fbx(os.path.join(MODEL_OUT, "lighthouse.fbx"), [o])


if __name__ == "__main__":
    build_broadleaf("tree_oak.fbx", 10.4, 0.40, 3.25, 3.65, 2.35, "BarkOak", "LeavesOak", seed=7, n_main=9, n_cards=190, lean=0.22, style="oak")
    build_broadleaf("tree_oak_b.fbx", 11.8, 0.34, 4.3, 2.95, 2.15, "BarkOak", "LeavesOak", seed=19, n_main=8, n_cards=175, lean=0.16, style="tall")
    build_broadleaf("tree_birch.fbx", 8.8, 0.21, 3.5, 2.25, 1.85, "BarkBirch", "LeavesBirch", seed=11, n_main=7, n_cards=170, lean=0.26, style="birch")
    build_broadleaf("tree_gold.fbx", 9.2, 0.30, 3.35, 3.0, 2.05, "BarkOak", "LeavesGold", seed=23, n_main=8, n_cards=165, lean=0.20, style="oak")
    build_pine("tree_pine.fbx", height=15.2, seed=17, radius=2.55, tiers=15, branches=7, cards_per=3.0)
    build_pine("tree_pine_b.fbx", height=17.6, seed=29, radius=2.35, tiers=17, branches=6, cards_per=2.0, lean=0.12)
    build_pine("tree_pine_far.fbx", height=15.0, seed=31, radius=2.75, tiers=12, branches=6, cards_per=2.0, lean=0.15)
    build_hedge()
    build_lupin("flower_lupin.fbx", "PetalPurple", (0.48, 0.28, 0.80), "PetalLilac", (0.72, 0.54, 0.92), seed=1, n_spikes=8)
    build_lupin("flower_lupin_pink.fbx", "PetalPink", (0.94, 0.50, 0.64), "PetalCream", (0.96, 0.88, 0.80), seed=2, n_spikes=8)
    build_daisy("flower_daisy.fbx", seed=3)
    build_poppy("flower_poppy.fbx", seed=4)
    build_buttercup("flower_buttercup.fbx", seed=5)
    build_rose_bush("flower_rose.fbx", "PetalRose", (0.90, 0.32, 0.44), seed=6)
    build_bench()
    build_deck_chair()
    build_birdbath()
    build_rose_arch()
    build_parasol()
    build_pavilion()
    build_cabin()
    build_fences()
    build_signpost()
    build_lamp_post()
    build_rocks()
    build_grass_tuft()
    build_firewood()
    build_beach_hut()
    build_sailboat("sailboat.fbx", "BoatHullWhite", (0.90, 0.88, 0.82), "BoatStripeNavy", (0.10, 0.20, 0.36), "SailMain", "SailJib", seed=1, cabin_name="BoatCabin")
    build_sailboat("sailboat_b.fbx", "BoatHullNavy", (0.08, 0.16, 0.30), "BoatStripeRed", (0.72, 0.20, 0.14), "SailMain", "SailCoral", seed=2, cabin_name="BoatCabin")
    build_lighthouse()
    print("NATURE ASSETS DONE")
