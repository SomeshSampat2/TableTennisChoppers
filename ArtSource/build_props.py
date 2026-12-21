"""Arena prop assets: palm tree, speaker stack, floodlight, parasol, lounger, surfboard, tiki torch, AC unit."""
import bpy
import bmesh
import math
import os
import sys
from mathutils import Vector, Matrix, Euler

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from blender_common import *
from build_athlete_parts import torus_ring


def assign_mats(obj, mats):
    obj.data.materials.clear()
    for m in mats:
        obj.data.materials.append(m)


# ----------------------------------------------------------------------------
def build_palm():
    clear()
    m_trunk = mat("PalmTrunk", (0.28, 0.19, 0.11), rough=0.85)
    m_frond = mat("PalmFrond", (0.10, 0.46, 0.13), rough=0.55)
    m_frond2 = mat("PalmFrondLight", (0.20, 0.58, 0.18), rough=0.55)
    m_coco = mat("Coconut", (0.16, 0.10, 0.05), rough=0.75)

    def trunk_pt(t):
        return Vector((0.62 * (t ** 1.7), 0.18 * math.sin(t * math.pi), 4.7 * t))

    # --- trunk with ring ridges
    rings, seg = 40, 14
    verts, faces = [], []
    for r in range(rings + 1):
        t = r / rings
        p = trunk_pt(t)
        tang = (trunk_pt(min(1, t + 0.01)) - trunk_pt(max(0, t - 0.01))).normalized()
        nrm = tang.cross(Vector((0, 1, 0))).normalized()
        bnm = tang.cross(nrm).normalized()
        rad = 0.165 * (1.0 - 0.45 * t) + 0.010 * math.sin(t * 44.0)
        if r < 3:
            rad *= 1.18 - 0.07 * r
        for s in range(seg):
            a = 2 * math.pi * s / seg
            verts.append(tuple(p + nrm * (math.cos(a) * rad) + bnm * (math.sin(a) * rad)))
    for r in range(rings):
        for s in range(seg):
            a = r * seg + s; b = r * seg + (s + 1) % seg
            c = (r + 1) * seg + (s + 1) % seg; d = (r + 1) * seg + s
            faces.append((a, b, c, d))
    me = bpy.data.meshes.new("Trunk"); me.from_pydata(verts, [], faces); me.update()
    trunk = link(bpy.data.objects.new("Trunk", me)); set_material(trunk, m_trunk)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    smooth(trunk, 50)
    objs = [trunk]

    crown = trunk_pt(1.0)

    # --- fronds
    def frond_verts(L, arch, droop, rise, az, pitch, roll=0.0, phase=0.0):
        Rz = Matrix.Rotation(az, 3, 'Z')
        Ry = Matrix.Rotation(pitch, 3, 'Y')
        Rr = Matrix.Rotation(roll, 3, 'X')

        def P(x, y, z):
            v = Vector((x, y, z))
            return crown + Rz @ Ry @ Rr @ v

        def path(t):
            x = L * t
            z = arch * math.sin(math.pi * t * 0.92) - droop * (t ** 1.9) + rise * t
            return Vector((x, 0, z))

        vv, ff = [], []

        def add_strip(base, side, length, w, lift):
            # 3 segments tapering leaflet curving down and slightly forward
            dirv = (side * 0.90 + Vector((0.18, 0, 0))).normalized()
            p0 = base
            p1 = base + dirv * (length * 0.42) + Vector((0, 0, lift * 0.35))
            p2 = base + dirv * (length * 0.78) + Vector((0, 0, -length * 0.12 + lift * 0.25))
            p3 = base + dirv * (length * 0.98) + Vector((0, 0, -length * 0.42))
            side_v = Vector((0.0, 0.22 if side.y >= 0 else -0.22, 0.0))  # leaflet width axis approx
            width_axis = (dirv.cross(Vector((0, 0, 1)))).normalized()
            i0 = len(vv)
            for (p, ww) in [(p0, w * 0.55), (p1, w), (p2, w * 0.78), (p3, 0.0)]:
                if ww <= 0.0001:
                    vv.append(tuple(P(p.x, p.y, p.z)))
                    vv.append(tuple(P(p.x, p.y, p.z)))
                else:
                    vv.append(tuple(P(*(p + width_axis * ww))))
                    vv.append(tuple(P(*(p - width_axis * ww))))
            for k in range(3):
                a = i0 + k * 2
                ff.append((a, a + 1, a + 3, a + 2))

        n_leaf = 20
        for j in range(n_leaf):
            tt = 0.14 + 0.84 * (j / (n_leaf - 1))
            base = path(tt)
            Lf = 0.60 * (math.sin(math.pi * min(1, max(0, (tt - 0.02) / 1.02))) ** 0.55) + 0.08
            for side in (Vector((0.12, 1, -0.10)), Vector((0.12, -1, -0.10))):
                add_strip(base, side.normalized(), Lf, 0.050, 0.10)

        # rachis strip
        i0 = len(vv)
        ns = 14
        for k in range(ns + 1):
            t = k / ns
            p = path(t)
            w = 0.035 * (1 - 0.75 * t) + 0.008
            vv.append(tuple(P(p.x, w, p.z)))
            vv.append(tuple(P(p.x, -w, p.z)))
        for k in range(ns):
            a = i0 + k * 2
            ff.append((a, a + 1, a + 3, a + 2))
        return vv, ff

    all_v, all_f = [], []
    specs = []
    n = 11
    for i in range(n):
        az = 2 * math.pi * i / n + (0.12 if i % 2 else -0.08)
        pitch = math.radians([-50, -32, -14, 4, 22, 38, 50, 40, 22, 2, -30][i])
        L = 2.15 + 0.3 * math.sin(i * 1.7)
        arch = 0.38 + 0.08 * math.sin(i * 2.3)
        droop = 0.50 + 0.10 * math.cos(i * 1.1)
        roll = math.radians(10 * math.sin(i * 2.9))
        specs.append((az, pitch, L, arch, droop, roll))

    # two meshes: darker lower fronds and lighter upper fronds
    buckets = {"dark": ([], []), "light": ([], [])}
    for i, (az, pitch, L, arch, droop, roll) in enumerate(specs):
        vv, ff = frond_verts(L, arch, droop, 0.0, az, pitch, roll)
        key = "dark" if pitch > math.radians(-20) else "light"
        bv, bf = buckets[key]
        off = len(bv)
        bv.extend(vv)
        bf.extend([tuple(idx + off for idx in f) for f in ff])
    for key, (vv, ff) in buckets.items():
        if not ff:
            continue
        me = bpy.data.meshes.new("Fronds_" + key); me.from_pydata(vv, [], ff); me.update()
        o = link(bpy.data.objects.new("Fronds_" + key, me)); set_material(o, m_frond if key == "dark" else m_frond2)
        smooth(o, 70)
        # make sure face normals point consistently up-ish
        objs.append(o)

    # --- crown bulb + coconuts
    bulb = uv_sphere("Crown", 0.24, loc=tuple(crown + Vector((0, 0, -0.05))), material=m_coco, segments=20, rings=12)
    bulb.scale = (1.0, 1.0, 0.9); activate(bulb); bpy.ops.object.transform_apply(scale=True)
    objs.append(bulb)
    for (dx, dy, dz) in [(0.18, 0.12, -0.22), (-0.16, 0.15, -0.20), (0.02, -0.20, -0.20)]:
        c = uv_sphere("Coconut", 0.125, loc=tuple(crown + Vector((dx, dy, dz))), material=m_coco, segments=18, rings=10)
        objs.append(c)

    tree = join_objects("PalmTree", objs)
    export_fbx(os.path.join(MODEL_OUT, "palm_tree.fbx"), [tree])


# ----------------------------------------------------------------------------
def build_speaker():
    clear()
    m_box = mat("SpeakerBox", (0.035, 0.038, 0.05), rough=0.5)
    m_cone = mat("SpeakerCone", (0.06, 0.065, 0.08), rough=0.55)
    m_edge = mat("SpeakerEdge", (0.14, 0.15, 0.18), metallic=0.4, rough=0.4)
    m_metal = mat("Metal", (0.55, 0.58, 0.63), metallic=0.9, rough=0.25)
    m_accent = mat("Accent", (0.1, 0.78, 1.0), rough=0.3, emission=(0.1, 0.78, 1.0), emit_strength=3.0)
    m_led = mat("LedRed", (1.0, 0.2, 0.1), emission=(1.0, 0.2, 0.1), emit_strength=4.0)
    objs = []

    def cabinet(zc, h, d, tilt_deg=0.0, width=0.60, cx=0.0, cy=0.0):
        # return list of objects built around origin, then tilt/park
        parts = []
        body = box("Cab", (width, d, h), loc=(0, 0, 0), material=m_box, bevel=0.025, segments=3)
        parts.append(body)
        # front face is -Y
        fy = -d / 2
        # ---- front cutout panel
        panel = box("FrontBaffle", (width * 0.86, 0.02, h * 0.86), loc=(0, fy - 0.006, 0), material=m_edge, bevel=0.01)
        parts.append(panel)
        return parts

    def add_cone(parts, x, z, r, depth, parent_front_y, width_mat=m_cone):
        # lathe rotated so axis points toward -Y (front)
        prof = [(0.0, 0.0), (r, 0.0), (r * 0.97, -0.025), (r * 0.78, -0.05), (r * 0.55, -0.035),
                (r * 0.28, -0.015), (r * 0.25, -0.055), (r * 0.12, -0.085), (0.0, -0.09)]
        c = lathe("SpeakerCone", [(p[0], p[1]) for p in prof], 28, m_cone)
        # lathe built around Z; rotate X +90 => local +Z maps to -Y? Rx(90): (x,y,z)->(x,-z,y): z-> -y. yes
        c.rotation_euler = (math.radians(90), 0, 0)
        c.location = (x, parent_front_y, z)
        parts.append(c)
        # surround ring
        ring = torus_ring("ConeRing", r * 1.04, r * 1.04, r * 0.075, 0, m_edge, seg=28, tube_seg=8)
        ring.rotation_euler = (math.radians(90), 0, 0)
        ring.location = (x, parent_front_y - 0.012, z)
        parts.append(ring)
        cap = uv_sphere("DustCap", r * 0.27, loc=(x, parent_front_y - 0.085, z), material=m_metal, segments=20, rings=10)
        cap.scale = (1, 0.45, 1); activate(cap); bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        parts.append(cap)

    def to_tilt(parts, tilt_deg, zc, cy=0.0, cx=0.0):
        bpy.context.view_layer.update()
        loc = Vector((cx, cy, zc))
        R = Matrix.Rotation(math.radians(tilt_deg), 4, 'X')
        for o in parts:
            o.matrix_world = Matrix.Translation(loc) @ R @ o.matrix_world
        bpy.context.view_layer.update()
        for o in parts:
            activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # bottom cabinet (sub + mid)
    parts = cabinet(0, 0.92, 0.50)
    fy = -0.25
    add_cone(parts, 0.0, -0.14, 0.205, 0.1, fy - 0.014)
    add_cone(parts, 0.0, 0.27, 0.115, 0.07, fy - 0.014)
    # handles, corner protectors, LED strip
    for sx in (-1, 1):
        parts.append(box("Handle", (0.03, 0.06, 0.22), loc=(sx * (0.30 + 0.005), 0.02, -0.05), material=m_metal, bevel=0.008))
        parts.append(box("CornerTop", (0.07, 0.52, 0.07), loc=(sx * 0.275, 0.0, 0.44), material=m_edge, bevel=0.02))
        parts.append(box("CornerBot", (0.07, 0.52, 0.07), loc=(sx * 0.275, 0.0, -0.44), material=m_edge, bevel=0.02))
    parts.append(box("LedStrip", (0.604, 0.03, 0.022), loc=(0, -0.235, 0.36), material=m_accent, bevel=0.006))
    parts.append(box("Badge", (0.16, 0.016, 0.035), loc=(0, -0.262, 0.37), material=m_metal, bevel=0.006))
    parts.append(uv_sphere("PowerLed", 0.012, loc=(0.24, -0.26, -0.38), material=m_led, segments=12, rings=8))
    to_tilt(parts, 0.0, 0.50)
    objs.extend(parts)

    # top cabinet (tilted back or forward slightly so it points up)
    parts = cabinet(0, 0.62, 0.42, width=0.60)
    fy = -0.21
    add_cone(parts, 0.0, 0.06, 0.155, 0.08, fy - 0.014)
    add_cone(parts, -0.12, -0.16, 0.060, 0.045, fy - 0.014)
    add_cone(parts, 0.12, -0.16, 0.060, 0.045, fy - 0.014)
    parts.append(box("Horn", (0.16, 0.06, 0.10), loc=(0.0, fy - 0.03, -0.20), material=m_edge, bevel=0.02))
    parts.append(box("LedStripTop", (0.604, 0.03, 0.022), loc=(0, -0.19, 0.255), material=m_accent, bevel=0.006))
    to_tilt(parts, -8.0, 1.27, cy=-0.02)
    objs.extend(parts)

    stack = join_objects("SpeakerStack", objs)
    export_fbx(os.path.join(MODEL_OUT, "speaker_stack.fbx"), [stack])


# ----------------------------------------------------------------------------
def build_floodlight():
    clear()
    m_metal = mat("Metal", (0.42, 0.45, 0.50), metallic=0.85, rough=0.3)
    m_dark = mat("FloodBody", (0.045, 0.05, 0.065), rough=0.45)
    m_panel = mat("LightPanel", (1.0, 0.96, 0.88), emission=(1.0, 0.95, 0.85), emit_strength=10.0, rough=0.3)
    m_accent = mat("Accent", (1.0, 0.55, 0.1), rough=0.3, emission=(1.0, 0.55, 0.1), emit_strength=3.0)
    objs = []
    # cross base
    for ang in (0, 90):
        objs.append(box("Foot", (1.05, 0.07, 0.055), loc=(0, 0, 0.045), rot=(0, 0, math.radians(ang)), material=m_dark, bevel=0.018))
    for sx in (-1, 1):
        for sy in (-1, 1):
            objs.append(cylinder("FootPad", 0.055, 0.035, loc=(sx * 0.48, sy * 0.02, 0.035), material=m_metal, verts=18, bevel=0.008))
    # telescoping pole
    objs.append(cylinder("PoleLower", 0.050, 1.45, loc=(0, 0, 0.78), material=m_dark, verts=24, bevel=0.008))
    objs.append(cylinder("PoleCollar", 0.068, 0.07, loc=(0, 0, 1.48), material=m_accent, verts=24, bevel=0.012))
    objs.append(cylinder("PoleUpper", 0.036, 1.35, loc=(0, 0, 2.15), material=m_metal, verts=24, bevel=0.006))
    # yoke
    objs.append(box("YokeBar", (0.86, 0.055, 0.055), loc=(0, 0, 2.83), material=m_dark, bevel=0.014))
    for sx in (-1, 1):
        objs.append(box("YokeArm", (0.05, 0.12, 0.28), loc=(sx * 0.415, 0, 2.94), material=m_dark, bevel=0.012))
        objs.append(cylinder("YokeKnob", 0.045, 0.068, loc=(sx * 0.445, 0, 2.98), rot=(0, math.radians(90), 0), material=m_accent, verts=20, bevel=0.01))
    # lamp head (tilted slightly downward)
    R = Matrix.Rotation(math.radians(-16), 4, 'X')
    center = Vector((0, 0, 2.99))
    parts = []
    parts.append(box("HeadHousing", (0.92, 0.13, 0.56), loc=(0, 0.015, 0), material=m_dark, bevel=0.035, segments=3))
    parts.append(box("HeadBezel", (0.86, 0.035, 0.50), loc=(0, -0.06, 0), material=m_metal, bevel=0.025, segments=2))
    # LED cells 4x2
    for ix in range(4):
        for iz in range(2):
            x = -0.30 + ix * 0.20
            z = -0.115 + iz * 0.23
            parts.append(box("LedCell", (0.170, 0.036, 0.195), loc=(x, -0.079, z), material=m_panel, bevel=0.022, segments=2))
    # cooling fins on back
    for i in range(8):
        parts.append(box("Fin", (0.016, 0.055, 0.48), loc=(-0.35 + i * 0.10, 0.105, 0), material=m_metal, bevel=0.004))
    bpy.context.view_layer.update()
    for o in parts:
        o.matrix_world = Matrix.Translation(center) @ R @ o.matrix_world
    bpy.context.view_layer.update()
    for o in parts:
        activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    objs.extend(parts)
    for o in objs:
        activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    light = join_objects("Floodlight", objs)
    export_fbx(os.path.join(MODEL_OUT, "floodlight.fbx"), [light])


# ----------------------------------------------------------------------------
def build_parasol():
    clear()
    m_pole = mat("ParasolWood", (0.45, 0.28, 0.13), rough=0.5)
    m_cream = mat("CanopyCream", (0.95, 0.89, 0.76), rough=0.7)
    m_teal = mat("CanopyTeal", (0.03, 0.50, 0.52), rough=0.7)
    m_base = mat("ParasolBase", (0.08, 0.09, 0.11), rough=0.6)
    m_metal = mat("Metal", (0.6, 0.62, 0.66), metallic=0.9, rough=0.25)
    objs = []
    # canopy: 16 gores alternating cream / teal, slight scallop on the rim
    seg, steps = 16, 7
    prof = [(0.02, 2.62), (0.28, 2.58), (0.62, 2.50), (0.98, 2.39), (1.30, 2.27), (1.52, 2.17), (1.60, 2.10)]
    verts, faces, fmat = [], [], []
    for i in range(seg):
        a0 = 2 * math.pi * i / seg
        for k, (r, z) in enumerate(prof):
            for sub in range(2):
                a = a0 + (math.pi / seg) * sub
                rr = r * (1.0 + (0.04 if (k == len(prof) - 1 and sub == 1) else 0.0))
                zz = z - (0.055 if (k >= len(prof) - 2 and sub == 1) else 0.0)
                verts.append((rr * math.cos(a), rr * math.sin(a), zz))
    per = len(prof) * 2
    for i in range(seg):
        ni = (i + 1) % seg
        for k in range(per - 1):
            a = i * per + k; b = i * per + k + 1
            c = ni * per + k + 1; d = ni * per + k
            faces.append((a, b, c, d)); fmat.append(i % 2)
    me = bpy.data.meshes.new("Canopy"); me.from_pydata(verts, [], faces); me.update()
    canopy = link(bpy.data.objects.new("Canopy", me))
    assign_mats(canopy, [m_cream, m_teal])
    for p, mi in zip(me.polygons, fmat):
        p.material_index = mi
    sol = canopy.modifiers.new("Solidify", 'SOLIDIFY'); sol.thickness = 0.025; sol.offset = -1.0; apply_mods(canopy)
    smooth(canopy, 50)
    objs.append(canopy)
    # scalloped valance fringe (small boxes at rim)
    for i in range(seg):
        a = 2 * math.pi * (i + 0.5) / seg
        objs.append(box("Valance", (0.32, 0.025, 0.10), loc=(1.56 * math.cos(a), 1.56 * math.sin(a), 2.06), rot=(0, 0, a + math.pi / 2), material=m_teal if i % 2 else m_cream, bevel=0.01))
    # pole + base + ribs
    objs.append(cylinder("Pole", 0.038, 2.58, loc=(0, 0, 1.29), material=m_pole, verts=20, bevel=0.006))
    objs.append(cylinder("Base", 0.30, 0.09, loc=(0, 0, 0.045), material=m_base, verts=32, bevel=0.02))
    objs.append(cylinder("BaseRing", 0.26, 0.035, loc=(0, 0, 0.10), material=m_metal, verts=32, bevel=0.008))
    objs.append(uv_sphere("Finial", 0.065, loc=(0, 0, 2.68), material=m_pole, segments=20, rings=10))
    for i in range(8):
        a = 2 * math.pi * i / 8
        objs.append(cyl_between("Rib", (0.04 * math.cos(a), 0.04 * math.sin(a), 2.48), (1.46 * math.cos(a), 1.46 * math.sin(a), 2.14), 0.014, m_metal, verts=8))
    for o in objs:
        activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    para = join_objects("Parasol", objs)
    export_fbx(os.path.join(MODEL_OUT, "parasol.fbx"), [para])


# ----------------------------------------------------------------------------
def build_lounge_chair():
    clear()
    m_wood = mat("ChairWood", (0.78, 0.68, 0.52), rough=0.55)
    m_cushion = mat("CushionTeal", (0.04, 0.52, 0.55), rough=0.85)
    m_cushion2 = mat("CushionCream", (0.95, 0.90, 0.80), rough=0.85)
    objs = []
    # seat frame (length 1.45 along Y, width 0.62) elevated 0.30
    for sx in (-1, 1):
        objs.append(box("SideRail", (0.055, 1.50, 0.07), loc=(sx * 0.29, 0.0, 0.30), material=m_wood, bevel=0.018))
        for sy in (-0.62, 0.58):
            objs.append(box("Leg", (0.06, 0.06, 0.30), loc=(sx * 0.27, sy, 0.15), material=m_wood, bevel=0.015))
    # seat slats
    for i in range(8):
        y = -0.66 + i * 0.155
        objs.append(box("Slat", (0.56, 0.10, 0.035), loc=(0, y, 0.31), material=m_wood, bevel=0.012))
    # backrest frame angled at rear (+Y)
    ang = math.radians(-40)
    back_c = Vector((0, 0.96, 0.60))
    Rb = Matrix.Rotation(ang, 4, 'X')
    parts = []
    for sx in (-1, 1):
        parts.append(box("BackRail", (0.055, 0.07, 0.90), loc=(sx * 0.29, 0, 0.42), material=m_wood, bevel=0.018))
    for i in range(5):
        parts.append(box("BackSlat", (0.56, 0.035, 0.10), loc=(0, 0.0, 0.10 + i * 0.165), material=m_wood, bevel=0.012))
    bpy.context.view_layer.update()
    for o in parts:
        o.matrix_world = Matrix.Translation(back_c) @ Rb @ o.matrix_world
    bpy.context.view_layer.update()
    for o in parts:
        activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    objs.extend(parts)
    # cushions
    objs.append(box("SeatCushion", (0.54, 0.82, 0.085), loc=(0, -0.30, 0.385), material=m_cushion, bevel=0.035, segments=3))
    objs.append(box("SeatCushion2", (0.54, 0.50, 0.085), loc=(0, 0.40, 0.385), material=m_cushion2, bevel=0.035, segments=3))
    # small pillow on backrest
    p = box("BackCushion", (0.50, 0.09, 0.62), loc=(0, 0.0, 0.44), material=m_cushion, bevel=0.04, segments=3)
    p.matrix_world = Matrix.Translation(back_c) @ Rb @ p.matrix_world
    activate(p); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    objs.append(p)
    for o in objs:
        activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    chair = join_objects("LoungeChair", objs)
    export_fbx(os.path.join(MODEL_OUT, "lounge_chair.fbx"), [chair])


# ----------------------------------------------------------------------------
def build_surfboard():
    clear()
    m_board = mat("BoardCoral", (0.96, 0.30, 0.25), rough=0.32)
    m_stripe = mat("BoardStripe", (0.98, 0.93, 0.80), rough=0.35)
    m_wood = mat("BoardStringer", (0.55, 0.34, 0.16), rough=0.5)
    m_fin = mat("BoardFin", (0.05, 0.06, 0.08), rough=0.4)
    # surfboard stands upright on its tail, in XZ plane, thickness along Y
    H = 2.05
    n = 72
    outline = []
    for i in range(n):
        a = 2 * math.pi * i / n
        c, s = math.cos(a), math.sin(a)
        # s > 0 = nose (pointed), s<0 = tail
        z = (H / 2) * math.copysign(abs(s) ** (0.92 if s > 0 else 0.80), s)
        tt = (z / (H / 2) + 1) / 2  # 0 tail -> 1 nose
        # width profile: wide around 45-60%, pointed nose, narrower tail
        wmax = 0.285
        if tt > 0.45:
            w = wmax * (1 - ((tt - 0.45) / 0.55) ** 1.7) ** 0.72 + 0.012
        else:
            w = wmax * (0.62 + 0.38 * math.sin((tt / 0.45) * math.pi * 0.5)) * (0.86 + 0.14 * (tt / 0.45))
        x = w * math.copysign(abs(c) ** (0.9), c)
        outline.append((x, z + H / 2 + 0.04))
    # board is lens-shaped in thickness: scale Y of outer verts? extrude and bevel
    board = extrude_outline("SurfboardBody", outline, -0.028, 0.028, material=m_board, bevel=0.024, bevel_segments=3, plane='XZ', smooth_angle=50)
    # center wood stringer
    stringer = box("Stringer", (0.022, 0.060, H * 0.94), loc=(0, 0, H / 2 + 0.06), material=m_wood, bevel=0.006)
    # diagonal cream stripes across the board
    stripes = []
    for i, zc in enumerate([0.82, 1.30, 1.72]):
        s = box("BoardStripe", (0.52 - abs(i - 1) * 0.07, 0.060, 0.105), loc=(0, 0, zc), rot=(0, math.radians(-32), 0), material=m_stripe, bevel=0.008)
        stripes.append(s)
    # fins at tail (back side)
    fins = []
    for dx in (-0.12, 0.12):
        fins.append(box("Fin", (0.018, 0.15, 0.22), loc=(dx, 0.095, 0.24), rot=(math.radians(-18), 0, 0), material=m_fin, bevel=0.01))
    parts = [board, stringer] + stripes + fins
    for o in parts:
        activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    sb = join_objects("Surfboard", parts)
    export_fbx(os.path.join(MODEL_OUT, "surfboard.fbx"), [sb])


# ----------------------------------------------------------------------------
def build_tiki():
    clear()
    m_bamboo = mat("TikiBamboo", (0.46, 0.30, 0.14), rough=0.65)
    m_rope = mat("TikiRope", (0.62, 0.48, 0.26), rough=0.9)
    m_bowl = mat("TikiBowl", (0.12, 0.10, 0.09), metallic=0.2, rough=0.55)
    m_flame = mat("TorchFlame", (1.0, 0.55, 0.10), emission=(1.0, 0.5, 0.08), emit_strength=8.0, rough=0.4)
    m_flame2 = mat("TorchFlameCore", (1.0, 0.9, 0.4), emission=(1.0, 0.85, 0.3), emit_strength=12.0, rough=0.4)
    objs = []
    # bamboo pole segments with ring nodes
    objs.append(cylinder("Pole", 0.040, 1.85, loc=(0, 0, 0.925), material=m_bamboo, verts=18, bevel=0.006))
    for z in [0.22, 0.58, 0.94, 1.30, 1.62]:
        objs.append(torus_ring("Node", 0.044, 0.044, 0.013, z, m_bamboo, seg=18, tube_seg=8))
    # rope wraps
    for z in [1.40, 1.46, 1.52]:
        objs.append(torus_ring("Rope", 0.047, 0.047, 0.011, z, m_rope, seg=18, tube_seg=8))
    # bowl
    bowl = lathe("Bowl", [(0.0, 1.66), (0.055, 1.68), (0.105, 1.74), (0.135, 1.86), (0.145, 1.92), (0.120, 1.935), (0.105, 1.90), (0.085, 1.80), (0.04, 1.74), (0.0, 1.72)], 28, m_bowl)
    objs.append(bowl)
    # stylized flame (teardrop lathe + side tongues)
    fl = lathe("Flame", [(0.0, 1.875), (0.085, 1.90), (0.105, 1.97), (0.085, 2.06), (0.050, 2.16), (0.022, 2.28), (0.0, 2.36)], 20, m_flame)
    fl.scale = (1.0, 1.0, 1.0)
    objs.append(fl)
    fl2 = lathe("FlameCore", [(0.0, 1.89), (0.05, 1.91), (0.062, 1.96), (0.04, 2.03), (0.015, 2.11), (0.0, 2.16)], 18, m_flame2)
    objs.append(fl2)
    for (dx, dy, h, tilt) in [(0.07, 0.02, 0.16, 22), (-0.065, 0.03, 0.13, -25), (0.01, -0.06, 0.12, 12)]:
        t = lathe("Tongue", [(0.0, 0.0), (0.036, 0.02), (0.042, 0.06), (0.025, 0.11), (0.0, h)], 14, m_flame)
        t.location = (dx, dy, 1.96); t.rotation_euler = (math.radians(8), math.radians(tilt), 0)
        objs.append(t)
    for o in objs:
        activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    tiki = join_objects("TikiTorch", objs)
    export_fbx(os.path.join(MODEL_OUT, "tiki_torch.fbx"), [tiki])


# ----------------------------------------------------------------------------
def build_ac_unit():
    clear()
    m_body = mat("ACBody", (0.42, 0.45, 0.50), metallic=0.35, rough=0.42)
    m_dark = mat("ACDark", (0.05, 0.055, 0.07), rough=0.5)
    m_metal = mat("Metal", (0.6, 0.63, 0.67), metallic=0.9, rough=0.28)
    m_accent = mat("Accent", (0.1, 0.78, 1.0), emission=(0.1, 0.78, 1.0), emit_strength=3.0, rough=0.3)
    objs = []
    objs.append(box("Body", (1.25, 0.72, 0.88), loc=(0, 0, 0.50), material=m_body, bevel=0.035, segments=3))
    objs.append(box("BaseSkidL", (0.10, 0.78, 0.10), loc=(-0.50, 0, 0.05), material=m_dark, bevel=0.02))
    objs.append(box("BaseSkidR", (0.10, 0.78, 0.10), loc=(0.50, 0, 0.05), material=m_dark, bevel=0.02))
    # top fan shroud
    objs.append(cylinder("FanShroud", 0.34, 0.06, loc=(-0.15, 0, 0.96), material=m_dark, verts=40, bevel=0.015))
    objs.append(cylinder("FanWell", 0.29, 0.065, loc=(-0.15, 0, 0.965), material=m_metal, verts=40))
    # grille rings
    for r in [0.08, 0.15, 0.22, 0.285]:
        objs.append(torus_ring("Grille", r, r, 0.012, 0.998, m_dark, seg=36, tube_seg=8))
        # centers? torus_ring is centered at origin, move x/y
    grille_objs = [o for o in objs if o.name.startswith("Grille")]
    for o in grille_objs:
        o.location = (-0.15, 0, 0.0)
    # crude: rings currently at world origin; reposition by baking mesh coords
    for o in grille_objs:
        activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # Instead rebuild rings at correct XY (torus_ring only supports center_y, so use ellipsoid-based simple bars)
    # Remove incorrectly placed rings and replace with grille bars + hub
    for o in grille_objs:
        bpy.data.objects.remove(o, do_unlink=True)
        objs.remove(o)
    for ang in [0, 45, 90, 135]:
        objs.append(box("GrilleBar", (0.60, 0.028, 0.022), loc=(-0.15, 0, 0.998), rot=(0, 0, math.radians(ang)), material=m_dark, bevel=0.008))
    objs.append(cylinder("FanHub", 0.085, 0.03, loc=(-0.15, 0, 0.99), material=m_body, verts=24, bevel=0.01))
    # front vents/louvers (front = -Y)
    for i in range(6):
        objs.append(box("Louver", (0.68, 0.035, 0.055), loc=(-0.17, -0.365, 0.28 + i * 0.105), rot=(math.radians(-22), 0, 0), material=m_dark, bevel=0.014))
    objs.append(box("ControlPanel", (0.20, 0.03, 0.50), loc=(0.45, -0.368, 0.52), material=m_dark, bevel=0.022))
    objs.append(box("PanelLed", (0.11, 0.02, 0.045), loc=(0.45, -0.388, 0.68), material=m_accent, bevel=0.008))
    # side pipes
    objs.append(cylinder("PipeA", 0.032, 0.42, loc=(0.635, 0.16, 0.55), material=m_metal, verts=16, bevel=0.006))
    objs.append(cylinder("PipeB", 0.024, 0.32, loc=(0.635, 0.04, 0.50), material=m_accent, verts=16, bevel=0.005))
    objs.append(box("BrandPlate", (0.22, 0.02, 0.06), loc=(-0.30, -0.368, 0.86), material=m_metal, bevel=0.008))
    for o in objs:
        activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ac = join_objects("ACUnit", objs)
    export_fbx(os.path.join(MODEL_OUT, "ac_unit.fbx"), [ac])


if __name__ == "__main__":
    build_palm()
    build_speaker()
    build_floodlight()
    build_parasol()
    build_lounge_chair()
    build_surfboard()
    build_tiki()
    build_ac_unit()
    print("PROPS DONE")
