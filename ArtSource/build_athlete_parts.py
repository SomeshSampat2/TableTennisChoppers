"""Stylized athlete body parts, exported separately with joint-local origins.

Blender axes: +Z up, -Y forward. Every part's origin is its joint pivot.
In Unity these map to +Y up, +Z forward. Limb parts extend down -Z (Unity -Y).
"""
import bpy
import bmesh
import math
import os
import sys
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from blender_common import *


def make_materials():
    return {
        "Skin": mat("Skin", (0.72, 0.46, 0.30), rough=0.52),
        "Jersey": mat("Jersey", (0.02, 0.55, 0.88), rough=0.7),
        "Shorts": mat("Shorts", (0.03, 0.05, 0.12), rough=0.72),
        "Trim": mat("Trim", (0.95, 0.97, 1.0), rough=0.6),
        "Accent": mat("Accent", (1.0, 0.72, 0.08), rough=0.45),
        "Hair": mat("Hair", (0.035, 0.025, 0.02), rough=0.42),
        "EyeWhite": mat("EyeWhite", (0.96, 0.96, 0.95), rough=0.25),
        "EyeDark": mat("EyeDark", (0.07, 0.04, 0.025), rough=0.2),
        "Mouth": mat("Mouth", (0.36, 0.10, 0.10), rough=0.5),
        "Shoe": mat("Shoe", (0.08, 0.10, 0.16), rough=0.55),
        "Sole": mat("Sole", (0.93, 0.93, 0.95), rough=0.55),
        "Sock": mat("Sock", (0.95, 0.96, 0.98), rough=0.8),
    }


# ----------------------------------------------------------------------------
# geometry helpers
# ----------------------------------------------------------------------------
def loft_z(name, sections, seg=28, power=2.4, mats=None, subsurf=0, scale_y=1.0):
    """Loft superellipse rings along Z. sections are sorted bottom -> top:
    dict(z, rx, ry, yoff=0, mat=idx). Band material comes from the upper section."""
    verts, faces, fmat = [], [], []
    n = len(sections)
    for s in sections:
        pts = superellipse(0.0, s.get("yoff", 0.0), s["rx"], s["ry"] * scale_y, seg, power)
        for (x, y) in pts:
            verts.append((x, y, s["z"]))
    for k in range(n - 1):
        mi = sections[k + 1].get("mat", 0)
        if mi < 0:
            mi = sections[k].get("mat", 0)
        for i in range(seg):
            j = (i + 1) % seg
            a = k * seg + i; b = k * seg + j
            c = (k + 1) * seg + j; d = (k + 1) * seg + i
            faces.append((a, b, c, d)); fmat.append(mi)
    faces.append(tuple(reversed(range(seg)))); fmat.append(sections[0].get("mat", 0))
    faces.append(tuple(range((n - 1) * seg, n * seg))); fmat.append(sections[-1].get("mat", 0))
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces); me.update()
    o = link(bpy.data.objects.new(name, me))
    for m in (mats or []):
        me.materials.append(m)
    for p, mi in zip(me.polygons, fmat):
        p.material_index = max(0, min(mi, len(me.materials) - 1))
    uv = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            ang = math.atan2(v.y, v.x) / (2 * math.pi) + 0.5
            uv.data[li].uv = (ang * 1.5, (v.z + 1.0) * 0.8)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    if subsurf > 0:
        mod = o.modifiers.new("Subsurf", 'SUBSURF'); mod.levels = subsurf; mod.render_levels = subsurf
        activate(o); bpy.ops.object.modifier_apply(modifier=mod.name)
    smooth(o, 55)
    return o


def torus_ring(name, rx, ry, tube, z, material, seg=40, tube_seg=10, power=2.0, center_y=0.0, y_tilt=0.0):
    verts, faces = [], []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        c, s = math.cos(a), math.sin(a)
        cx = rx * math.copysign(abs(c) ** (2.0 / power), c)
        cy = ry * math.copysign(abs(s) ** (2.0 / power), s)
        nx, ny = c / max(rx, 1e-4), s / max(ry, 1e-4)
        nl = math.hypot(nx, ny) or 1.0
        nx, ny = nx / nl, ny / nl
        for k in range(tube_seg):
            b = 2 * math.pi * k / tube_seg
            ox = tube * math.cos(b); oz = tube * math.sin(b)
            verts.append((cx + nx * ox, center_y + cy + ny * ox + oz * y_tilt, z + oz))
    for i in range(seg):
        for k in range(tube_seg):
            a0 = i * tube_seg + k; a1 = i * tube_seg + (k + 1) % tube_seg
            b0 = ((i + 1) % seg) * tube_seg + k; b1 = ((i + 1) % seg) * tube_seg + (k + 1) % tube_seg
            faces.append((a0, b0, b1, a1))
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    o = link(bpy.data.objects.new(name, me)); set_material(o, material)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    smooth(o, 60)
    return o


def ellipsoid(name, center, scale, material, segs=28, rings=16, rot=(0, 0, 0)):
    o = uv_sphere(name, 1.0, loc=center, material=material, segments=segs, rings=rings)
    o.scale = scale; o.rotation_euler = rot
    activate(o); bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return o


def _catmull(p0, p1, p2, p3, t):
    t2, t3 = t * t, t * t * t
    return 0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3)


def tapered_tube(name, pts, radii, material, samples=10, seg=12, flatten=1.0):
    """Smooth tapered lock along a Catmull-Rom spline. radii per control point."""
    P = [Vector(p) for p in pts]
    R = list(radii)
    extP = [P[0] + (P[0] - P[1])] + P + [P[-1] + (P[-1] - P[-2])]
    extR = [R[0]] + R + [R[-1]]
    samples_pts, samples_r = [], []
    n = len(P)
    for i in range(n - 1):
        for k in range(samples):
            t = k / samples
            samples_pts.append(_catmull(extP[i], extP[i + 1], extP[i + 2], extP[i + 3], t))
            r = _catmull(extR[i], extR[i + 1], extR[i + 2], extR[i + 3], t) if False else (R[i] * (1 - t) + R[i + 1] * t)
            samples_r.append(max(0.001, r))
    samples_pts.append(P[-1]); samples_r.append(max(0.001, R[-1]))
    m = len(samples_pts)
    verts, faces = [], []
    prev_n = None
    for i in range(m):
        if i == 0:
            tang = (samples_pts[1] - samples_pts[0]).normalized()
        elif i == m - 1:
            tang = (samples_pts[-1] - samples_pts[-2]).normalized()
        else:
            tang = (samples_pts[i + 1] - samples_pts[i - 1]).normalized()
        ref = Vector((0, 1, 0)) if abs(tang.y) < 0.85 else Vector((1, 0, 0))
        nrm = tang.cross(ref)
        if nrm.length < 1e-5:
            nrm = tang.cross(Vector((0, 0, 1)))
        nrm.normalize()
        binrm = tang.cross(nrm).normalized()
        for k in range(seg):
            a = 2 * math.pi * k / seg
            off = nrm * (math.cos(a) * samples_r[i]) + binrm * (math.sin(a) * samples_r[i] * flatten)
            verts.append(tuple(samples_pts[i] + off))
    for i in range(m - 1):
        for k in range(seg):
            a = i * seg + k; b = i * seg + (k + 1) % seg
            c = (i + 1) * seg + (k + 1) % seg; d = (i + 1) * seg + k
            faces.append((a, b, c, d))
    faces.append(tuple(reversed(range(seg))))
    faces.append(tuple(range((m - 1) * seg, m * seg)))
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    o = link(bpy.data.objects.new(name, me)); set_material(o, material)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    smooth(o, 60)
    return o


def export_part(name, objs):
    for o in objs:
        activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    joined = join_objects(name, objs) if len(objs) > 1 else objs[0]
    joined.name = name
    activate(joined); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    export_fbx(os.path.join(MODEL_OUT, "parts", name + ".fbx"), [joined])
    return joined


# ----------------------------------------------------------------------------
def build_pelvis():
    clear(); M = make_materials()
    shorts, trim, accent = M["Shorts"], M["Trim"], M["Accent"]
    secs = [
        dict(z=-0.130, rx=0.052, ry=0.070, yoff=0.006, mat=0),
        dict(z=-0.118, rx=0.110, ry=0.098, yoff=0.004, mat=0),
        dict(z=-0.075, rx=0.148, ry=0.113, yoff=0.002, mat=0),
        dict(z=-0.025, rx=0.158, ry=0.116, mat=0),
        dict(z=0.028, rx=0.154, ry=0.109, mat=0),
        dict(z=0.052, rx=0.150, ry=0.105, mat=1),
        dict(z=0.070, rx=0.147, ry=0.103, mat=2),
        dict(z=0.092, rx=0.144, ry=0.100, mat=1),
    ]
    body = loft_z("Pelvis", secs, seg=32, power=2.7, mats=[shorts, trim, accent], subsurf=1)
    export_part("pelvis", [body])


def build_torso():
    clear(); M = make_materials()
    jersey, trim, accent = M["Jersey"], M["Trim"], M["Accent"]
    secs = [
        dict(z=-0.012, rx=0.145, ry=0.098, yoff=0.004, mat=0),
        dict(z=0.014, rx=0.151, ry=0.103, yoff=0.003, mat=1),
        dict(z=0.045, rx=0.150, ry=0.102, yoff=0.002, mat=0),
        dict(z=0.110, rx=0.153, ry=0.103, yoff=-0.002, mat=0),
        dict(z=0.185, rx=0.168, ry=0.112, yoff=-0.006, mat=0),
        dict(z=0.265, rx=0.192, ry=0.124, yoff=-0.010, mat=0),
        dict(z=0.330, rx=0.207, ry=0.127, yoff=-0.010, mat=0),
        dict(z=0.378, rx=0.202, ry=0.117, yoff=-0.006, mat=0),
        dict(z=0.412, rx=0.168, ry=0.099, yoff=0.0, mat=0),
        dict(z=0.438, rx=0.108, ry=0.080, yoff=0.004, mat=0),
        dict(z=0.454, rx=0.074, ry=0.068, yoff=0.006, mat=0),
    ]
    torso = loft_z("Torso", secs, seg=36, power=2.6, mats=[jersey, trim], subsurf=1)
    parts = [torso]
    # crew collar
    parts.append(torus_ring("Collar", 0.075, 0.069, 0.0110, 0.457, trim, seg=44, tube_seg=10, power=2.2, center_y=0.006, y_tilt=-0.10))
    # clean athletic chest crest (viewer's right chest = character's left = +X)
    parts.append(ellipsoid("Crest", (0.086, -0.124, 0.322), (0.025, 0.012, 0.031), trim, segs=22, rings=12))
    parts.append(ellipsoid("CrestAccent", (0.086, -0.131, 0.322), (0.015, 0.008, 0.019), accent, segs=18, rings=10))
    export_part("torso", parts)


def build_head():
    clear(); M = make_materials()
    skin, white, dark, mouth, accent, hair = M["Skin"], M["EyeWhite"], M["EyeDark"], M["Mouth"], M["Accent"], M["Hair"]
    neck = loft_z("Neck", [
        dict(z=-0.075, rx=0.060, ry=0.058, mat=0),
        dict(z=-0.02, rx=0.055, ry=0.055, mat=0),
        dict(z=0.035, rx=0.056, ry=0.057, yoff=0.004, mat=0),
        dict(z=0.062, rx=0.060, ry=0.060, yoff=0.006, mat=0),
    ], seg=24, power=2.2, mats=[skin], subsurf=1)
    cz = 0.140
    head = uv_sphere("Head", 1.0, material=skin, segments=44, rings=30)
    for v in head.data.vertices:
        x, y, z = v.co.x * 0.098, v.co.y * 0.112, v.co.z * 0.130
        if z < 0:
            t = min(1.0, -z / 0.130)
            x *= 1.0 - 0.24 * (t ** 1.7)
            y *= 1.0 - 0.14 * (t ** 1.5)
            if y < 0:
                y -= 0.012 * (t ** 1.8)   # chin forward
        if y > 0.045:
            y *= 0.94
        v.co = (x, y, z + cz)
    smooth(head, 60)
    parts = [neck, head]

    for sx in (-1, 1):
        parts.append(ellipsoid("Ear", (sx * 0.097, 0.012, cz - 0.006), (0.015, 0.023, 0.034), skin, segs=20, rings=12, rot=(0, math.radians(sx * -6), 0)))
    # nose: compact, slightly angular
    parts.append(ellipsoid("Nose", (0.0, -0.111, cz - 0.012), (0.016, 0.023, 0.030), skin, segs=20, rings=14))
    parts.append(ellipsoid("NoseTip", (0.0, -0.123, cz - 0.024), (0.014, 0.013, 0.014), skin, segs=16, rings=10))

    # confident almond eyes (tilted upward at the outer corners, tucked into the face)
    for sx in (-1, 1):
        ex = sx * 0.040
        tilt = math.radians(sx * -11)
        parts.append(ellipsoid("EyeSocket", (ex, -0.097, cz + 0.024), (0.031, 0.012, 0.019), M["Skin"], segs=20, rings=12, rot=(0, tilt, 0)))
        parts.append(ellipsoid("EyeWhite", (ex, -0.1015, cz + 0.0235), (0.024, 0.0075, 0.0115), white, segs=24, rings=14, rot=(0, tilt, 0)))
        parts.append(ellipsoid("Iris", (ex - sx * 0.004, -0.1068, cz + 0.023), (0.0115, 0.0050, 0.0115), dark, segs=20, rings=12, rot=(0, tilt, 0)))
        parts.append(ellipsoid("Pupil", (ex - sx * 0.004, -0.1098, cz + 0.023), (0.0068, 0.0036, 0.0072), M["Hair"], segs=16, rings=10))
        parts.append(ellipsoid("EyeGlint", (ex - sx * 0.004 + 0.0036, -0.1122, cz + 0.0272), (0.0024, 0.0018, 0.0028), white, segs=10, rings=8))
        # upper eyeliner line for definition
        parts.append(tapered_tube("Lid", [(ex - 0.024, -0.104, cz + 0.0265), (ex, -0.110, cz + 0.0345), (ex + 0.024, -0.103, cz + 0.0275)],
                                  [0.0025, 0.0038, 0.0025], hair, samples=6, seg=8))
        # determined eyebrows, inner ends slightly lower
        parts.append(box("Brow", (0.043, 0.011, 0.010), loc=(sx * 0.041, -0.102, cz + 0.050), rot=(0, math.radians(sx * -13), 0), material=hair, bevel=0.004, segments=2))
    # subtle smirk, slightly asymmetric
    pts = [(-0.025, -0.099, cz - 0.054), (-0.012, -0.1055, cz - 0.061), (0.002, -0.107, cz - 0.0625),
           (0.016, -0.1045, cz - 0.059), (0.030, -0.096, cz - 0.050)]
    parts.append(tapered_tube("Mouth", pts, [0.0026, 0.0036, 0.0038, 0.0034, 0.0022], mouth, samples=6, seg=8))

    hb_z = cz + 0.070
    parts.append(torus_ring("Headband", 0.1010, 0.1140, 0.0115, hb_z, accent, seg=48, tube_seg=10, power=2.15, center_y=0.0, y_tilt=-0.10))
    parts.append(torus_ring("HeadbandStripe", 0.1032, 0.1164, 0.0035, hb_z - 0.002, white, seg=48, tube_seg=8, power=2.15, center_y=0.0, y_tilt=-0.10))
    export_part("head", parts)


def hair_cap(czoff=0.004, cutoff_deg=27, rx=0.1045, ry=0.1185, rz=0.1365, thickness=0.010, seg=44, rings=22):
    cz = 0.140
    start = math.radians(cutoff_deg)
    verts, faces = [], []
    for r in range(rings + 1):
        lat = start + (math.pi / 2 - start) * (r / rings)
        for s in range(seg):
            lon = 2 * math.pi * s / seg
            verts.append((rx * math.cos(lat) * math.cos(lon), 0.004 + ry * math.cos(lat) * math.sin(lon), cz + czoff + rz * math.sin(lat)))
    for r in range(rings):
        for s in range(seg):
            a = r * seg + s; b = r * seg + (s + 1) % seg
            c = (r + 1) * seg + (s + 1) % seg; d = (r + 1) * seg + s
            faces.append((a, b, c, d))
    me = bpy.data.meshes.new("HairCapMesh"); me.from_pydata(verts, [], faces); me.update()
    o = link(bpy.data.objects.new("HairCap", me)); set_material(o, mat("Hair", (0.035, 0.025, 0.02)))
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    sol = o.modifiers.new("Solidify", 'SOLIDIFY'); sol.thickness = thickness; sol.offset = 1.0; apply_mods(o)
    smooth(o, 60)
    return o


def build_hair_fade():
    clear(); M = make_materials()
    cz = 0.140
    cap = hair_cap(cutoff_deg=27, thickness=0.009)
    parts = [cap]
    for sx in (-1, 1):
        parts.append(ellipsoid("Sideburn", (sx * 0.094, 0.022, cz + 0.014), (0.011, 0.028, 0.036), M["Hair"], segs=16, rings=10))
    export_part("hair_fade", parts)


def build_hair_spiky():
    clear(); M = make_materials()
    hair = M["Hair"]; cz = 0.140; Z = cz
    cap = hair_cap(cutoff_deg=27, thickness=0.010)
    parts = [cap]
    # unified swept-back hair volume
    parts.append(ellipsoid("QuiffBase", (0.0, 0.002, Z + 0.128), (0.099, 0.114, 0.058), hair, segs=32, rings=18, rot=(math.radians(-8), 0, 0)))
    parts.append(ellipsoid("QuiffFront", (0.0, -0.052, Z + 0.132), (0.086, 0.072, 0.052), hair, segs=28, rings=16, rot=(math.radians(-20), 0, 0)))
    locks = [
        # center swept-back wave
        ([(0.000, -0.092, Z + 0.104), (0.004, -0.112, Z + 0.148), (0.012, -0.072, Z + 0.188), (0.022, -0.006, Z + 0.196), (0.036, 0.062, Z + 0.172), (0.046, 0.118, Z + 0.128)],
         [0.026, 0.040, 0.042, 0.034, 0.022, 0.004]),
        # side waves sweeping back along the temples
        ([(0.048, -0.084, Z + 0.100), (0.076, -0.094, Z + 0.134), (0.098, -0.052, Z + 0.162), (0.106, 0.008, Z + 0.164), (0.100, 0.070, Z + 0.140), (0.086, 0.112, Z + 0.104)],
         [0.024, 0.035, 0.034, 0.026, 0.016, 0.004]),
        ([(-0.046, -0.086, Z + 0.100), (-0.078, -0.090, Z + 0.132), (-0.102, -0.044, Z + 0.156), (-0.108, 0.014, Z + 0.156), (-0.100, 0.070, Z + 0.132), (-0.084, 0.110, Z + 0.100)],
         [0.024, 0.036, 0.034, 0.026, 0.016, 0.004]),
        # two upper side ridges
        ([(0.030, -0.088, Z + 0.116), (0.036, -0.098, Z + 0.154), (0.052, -0.052, Z + 0.184), (0.066, 0.016, Z + 0.178), (0.070, 0.086, Z + 0.138)],
         [0.020, 0.030, 0.030, 0.022, 0.005]),
        ([(-0.028, -0.088, Z + 0.116), (-0.040, -0.096, Z + 0.152), (-0.058, -0.048, Z + 0.180), (-0.070, 0.018, Z + 0.172), (-0.072, 0.084, Z + 0.134)],
         [0.020, 0.030, 0.030, 0.022, 0.005]),
    ]
    for pts, radii in locks:
        parts.append(tapered_tube("Lock", pts, radii, hair, samples=9, seg=14))
    export_part("hair_spiky", parts)


def build_hair_bun():
    clear(); M = make_materials()
    hair = M["Hair"]; accent = M["Accent"]; cz = 0.140; Z = cz
    cap = hair_cap(cutoff_deg=27, thickness=0.010)
    parts = [cap]
    # top bun (two merged lobes for a natural shape) + tie
    parts.append(ellipsoid("Bun", (0.006, 0.050, Z + 0.158), (0.058, 0.058, 0.052), hair, segs=28, rings=18))
    parts.append(ellipsoid("BunKnot", (0.018, 0.074, Z + 0.166), (0.036, 0.036, 0.032), hair, segs=22, rings=14, rot=(0.4, 0.2, 0.5)))
    parts.append(torus_ring("HairTie", 0.044, 0.044, 0.011, Z + 0.142, accent, seg=32, tube_seg=10, power=2.0, center_y=0.040))
    # side-parted fringe sweeping across the forehead and tucking behind the ear
    parts.append(tapered_tube("FringeA", [(0.072, -0.086, Z + 0.102), (0.036, -0.112, Z + 0.106), (-0.018, -0.118, Z + 0.104), (-0.070, -0.098, Z + 0.090), (-0.100, -0.052, Z + 0.070)],
                              [0.022, 0.030, 0.030, 0.024, 0.008], hair, samples=9, seg=14))
    parts.append(tapered_tube("FringeB", [(-0.060, -0.096, Z + 0.110), (-0.094, -0.066, Z + 0.104), (-0.110, -0.020, Z + 0.082), (-0.106, 0.032, Z + 0.066)],
                              [0.028, 0.026, 0.022, 0.008], hair, samples=8, seg=14))
    parts.append(tapered_tube("FringeC", [(0.088, -0.056, Z + 0.078), (0.100, -0.012, Z + 0.072), (0.106, 0.040, Z + 0.064), (0.098, 0.090, Z + 0.066)],
                              [0.022, 0.026, 0.024, 0.008], hair, samples=8, seg=14))
    export_part("hair_bun", parts)


def build_upper_arm():
    clear(); M = make_materials()
    jersey, trim, skin = M["Jersey"], M["Trim"], M["Skin"]
    secs = [
        dict(z=-0.325, rx=0.036, ry=0.036, mat=2),
        dict(z=-0.300, rx=0.043, ry=0.043, mat=2),
        dict(z=-0.235, rx=0.047, ry=0.048, mat=2),
        dict(z=-0.170, rx=0.053, ry=0.055, mat=2),
        dict(z=-0.142, rx=0.057, ry=0.058, mat=1),
        dict(z=-0.122, rx=0.061, ry=0.062, mat=1),
        dict(z=-0.108, rx=0.062, ry=0.063, mat=0),
        dict(z=-0.060, rx=0.066, ry=0.067, mat=0),
        dict(z=-0.015, rx=0.068, ry=0.069, mat=0),
        dict(z=0.024, rx=0.056, ry=0.058, mat=0),
        dict(z=0.050, rx=0.030, ry=0.032, mat=0),
    ]
    arm = loft_z("UpperArm", secs, seg=28, power=2.0, mats=[jersey, trim, skin], subsurf=1)
    stripe = torus_ring("SleeveCuff", 0.0605, 0.0615, 0.0080, -0.132, trim, seg=32, tube_seg=8)
    export_part("upper_arm", [arm, stripe])


def build_forearm():
    clear(); M = make_materials()
    skin, accent, trim = M["Skin"], M["Accent"], M["Trim"]
    secs = [
        dict(z=-0.278, rx=0.033, ry=0.034, mat=0),
        dict(z=-0.255, rx=0.037, ry=0.038, mat=0),
        dict(z=-0.238, rx=0.043, ry=0.044, mat=1),
        dict(z=-0.212, rx=0.045, ry=0.046, mat=1),
        dict(z=-0.196, rx=0.044, ry=0.045, mat=2),
        dict(z=-0.176, rx=0.048, ry=0.049, mat=0),
        dict(z=-0.120, rx=0.054, ry=0.055, yoff=0.003, mat=0),
        dict(z=-0.070, rx=0.060, ry=0.060, yoff=0.004, mat=0),
        dict(z=-0.035, rx=0.056, ry=0.056, mat=0),
        dict(z=0.005, rx=0.044, ry=0.044, mat=0),
        dict(z=0.028, rx=0.024, ry=0.024, mat=0),
    ]
    arm = loft_z("Forearm", secs, seg=28, power=2.0, mats=[skin, accent, accent], subsurf=1)
    stripe = torus_ring("WristStripe", 0.0445, 0.0455, 0.0055, -0.222, trim, seg=30, tube_seg=8)
    export_part("forearm", [arm, stripe])


def build_hand():
    clear(); M = make_materials()
    skin = M["Skin"]
    palm = ellipsoid("Palm", (0.0, 0.0, -0.045), (0.040, 0.050, 0.060), skin, segs=24, rings=16)
    knuckles = ellipsoid("Knuckles", (0.0, -0.010, -0.083), (0.043, 0.052, 0.038), skin, segs=22, rings=14)
    thumb = ellipsoid("Thumb", (0.030, -0.032, -0.036), (0.024, 0.027, 0.044), skin, segs=20, rings=12, rot=(math.radians(-20), math.radians(25), 0))
    f1 = ellipsoid("FingerA", (0.023, -0.042, -0.070), (0.016, 0.028, 0.026), skin, segs=16, rings=10)
    f2 = ellipsoid("FingerB", (0.002, -0.047, -0.074), (0.016, 0.030, 0.027), skin, segs=16, rings=10)
    f3 = ellipsoid("FingerC", (-0.019, -0.043, -0.071), (0.015, 0.028, 0.025), skin, segs=16, rings=10)
    export_part("hand", [palm, knuckles, thumb, f1, f2, f3])


def build_thigh():
    clear(); M = make_materials()
    shorts, trim, skin = M["Shorts"], M["Trim"], M["Skin"]
    secs = [
        dict(z=-0.478, rx=0.030, ry=0.032, mat=2),
        dict(z=-0.455, rx=0.052, ry=0.055, mat=2),
        dict(z=-0.420, rx=0.061, ry=0.064, mat=2),
        dict(z=-0.370, rx=0.069, ry=0.073, mat=2),
        dict(z=-0.330, rx=0.080, ry=0.084, mat=2),
        dict(z=-0.322, rx=0.092, ry=0.095, mat=2),   # hem edge
        dict(z=-0.308, rx=0.098, ry=0.100, mat=1),   # trim cuff band
        dict(z=-0.292, rx=0.099, ry=0.101, mat=0),
        dict(z=-0.240, rx=0.100, ry=0.102, mat=0),
        dict(z=-0.150, rx=0.100, ry=0.103, mat=0),
        dict(z=-0.070, rx=0.096, ry=0.100, mat=0),
        dict(z=-0.010, rx=0.088, ry=0.094, mat=0),
        dict(z=0.022, rx=0.070, ry=0.080, mat=0),
        dict(z=0.038, rx=0.045, ry=0.056, mat=0),
    ]
    leg = loft_z("Thigh", secs, seg=30, power=2.1, mats=[shorts, trim, skin], subsurf=1, scale_y=1.0)
    export_part("thigh", [leg])


def build_shin():
    clear(); M = make_materials()
    skin, sock, accent, trim = M["Skin"], M["Sock"], M["Accent"], M["Trim"]
    secs = [
        dict(z=-0.455, rx=0.030, ry=0.034, mat=2),
        dict(z=-0.438, rx=0.040, ry=0.045, mat=2),
        dict(z=-0.385, rx=0.046, ry=0.050, mat=2),
        dict(z=-0.372, rx=0.050, ry=0.054, mat=2),
        dict(z=-0.350, rx=0.050, ry=0.054, mat=1),
        dict(z=-0.334, rx=0.052, ry=0.056, mat=0),
        dict(z=-0.255, rx=0.060, ry=0.066, yoff=0.010, mat=0),
        dict(z=-0.160, rx=0.071, ry=0.079, yoff=0.012, mat=0),
        dict(z=-0.085, rx=0.068, ry=0.073, yoff=0.008, mat=0),
        dict(z=-0.030, rx=0.063, ry=0.065, mat=0),
        dict(z=0.010, rx=0.058, ry=0.059, mat=0),
        dict(z=0.036, rx=0.036, ry=0.036, mat=0),
    ]
    shin = loft_z("Shin", secs, seg=28, power=2.0, mats=[skin, accent, sock], subsurf=1)
    stripe = torus_ring("SockStripe", 0.050, 0.054, 0.0045, -0.358, trim, seg=30, tube_seg=8, center_y=0.002)
    export_part("shin", [shin, stripe])


def shoe_outline(n=40):
    pts = []
    yc = -0.055
    for i in range(n):
        a = 2 * math.pi * i / n
        c, s = math.cos(a), math.sin(a)
        yy = yc - 0.140 * (1 if s > 0 else -1) * abs(s) ** 0.85
        w = 0.050 + 0.010 * (1 if s > 0 else -1) * s * 0.6
        if s > 0.55:
            w *= 1.0 - 0.18 * ((s - 0.55) / 0.45) ** 1.5
        elif s < -0.5:
            w *= 1.0 - 0.15 * ((-s - 0.5) / 0.5) ** 1.5
        xx = w * math.copysign(abs(c) ** 0.82, c) - 0.008 * max(0.0, s)
        pts.append((xx, yy))
    return pts


def build_shoe():
    clear(); M = make_materials()
    shoe, sole, trim, accent = M["Shoe"], M["Sole"], M["Trim"], M["Accent"]
    outline = shoe_outline(40)
    sole_o = extrude_outline("Sole", outline, -0.095, -0.062, material=sole, bevel=0.010, bevel_segments=3, plane='XY', smooth_angle=45)
    parts = [sole_o]
    for sx in (-1, 1):
        parts.append(box("SoleStripe", (0.012, 0.21, 0.012), loc=(sx * 0.050, -0.055, -0.073), material=accent, bevel=0.004, segments=2))
    parts.append(ellipsoid("Upper", (0.0, -0.058, -0.018), (0.050, 0.132, 0.064), shoe, segs=28, rings=18))
    parts.append(ellipsoid("ToeCap", (0.0, -0.148, -0.034), (0.046, 0.050, 0.042), sole, segs=24, rings=14))
    parts.append(ellipsoid("HeelCounter", (0.0, 0.025, -0.010), (0.046, 0.055, 0.058), trim, segs=22, rings=14))
    parts.append(torus_ring("AnkleCollar", 0.048, 0.056, 0.017, 0.014, trim, seg=32, tube_seg=10, power=2.2))
    parts.append(ellipsoid("Tongue", (0.0, -0.020, 0.030), (0.034, 0.034, 0.036), accent, segs=20, rings=12, rot=(math.radians(22), 0, 0)))
    for i, (yy, zz) in enumerate([(-0.060, 0.042), (-0.088, 0.030), (-0.114, 0.010)]):
        parts.append(box("Lace", (0.062, 0.010, 0.008), loc=(0.0, yy, zz), rot=(math.radians(35 + i * 8), 0, 0), material=trim, bevel=0.003, segments=2))
    export_part("shoe", parts)


def build_all():
    os.makedirs(os.path.join(MODEL_OUT, "parts"), exist_ok=True)
    build_pelvis(); build_torso(); build_head()
    build_hair_fade(); build_hair_spiky(); build_hair_bun()
    build_upper_arm(); build_forearm(); build_hand()
    build_thigh(); build_shin(); build_shoe()
    print("ATHLETE PARTS DONE")


if __name__ == "__main__":
    build_all()
