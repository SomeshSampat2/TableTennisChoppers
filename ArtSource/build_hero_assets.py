"""Hero table tennis assets (natural revamp): ITTF tournament table + pro net,
aligned pro paddle, 40+ ball.  Blender 5.x, run headless:
  /Applications/Blender.app/Contents/MacOS/Blender -b --python build_hero_assets.py
"""
import bpy
import bmesh
import math
import os
import sys
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from blender_common import *


def P(name, rgb, rough=0.5, metallic=0.0, emit=None, emit_strength=1.0):
    return mat(name, rgb, metallic=metallic, rough=rough, emission=emit, emit_strength=emit_strength)


def assign_slot(obj, material):
    obj.data.materials.append(material)
    return len(obj.data.materials) - 1


def rounded_rect(w, d, r, n=10):
    pts = []
    hw, hd = w * 0.5, d * 0.5
    cx, cy = hw - r, hd - r
    corners = [(cx, cy, 0), (-cx, cy, 90), (-cx, -cy, 180), (cx, -cy, 270)]
    for (ox, oy, a0) in corners:
        for i in range(n + 1):
            a = math.radians(a0 + 90.0 * i / n)
            pts.append((ox + r * math.cos(a), oy + r * math.sin(a)))
    return pts


def planar_uv_rect(obj, u_axis, v_axis, umin, umax, vmin, vmax, flip_u=False, flip_v=False, only=None):
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    for poly in me.polygons:
        if only is not None and not only(poly):
            continue
        for li in poly.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            ua, va = v[u_axis], v[v_axis]
            u = (ua - umin) / (umax - umin)
            vv = (va - vmin) / (vmax - vmin)
            if flip_u: u = 1.0 - u
            if flip_v: vv = 1.0 - vv
            uv[li].uv = (u, vv)


def set_origin_world(obj, loc=(0, 0, 0)):
    bpy.context.scene.cursor.location = loc
    activate(obj)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')


def mesh_obj(name, verts, faces, material=None, uvs=None, smooth_shade=False):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    o = link(bpy.data.objects.new(name, me))
    if material:
        set_material(o, material)
    if uvs is not None:
        uvl = me.uv_layers.new(name="UVMap")
        for poly in me.polygons:
            for li in poly.loop_indices:
                uvl.data[li].uv = uvs[me.loops[li].vertex_index]
    if smooth_shade:
        for p in me.polygons: p.use_smooth = True
    return o


# ======================================================================
# 1. TABLE
# ======================================================================
def add_net_box(verts, faces, x0, z0, x1, z1, t, y0=0.0):
    """Axis-aligned cord box from (x0,0,z0) to (x1,0,z1), square t, centered on y0."""
    hx, hz, hy = t * 0.5, t * 0.5, t * 0.5
    # 8 corners: around segment endpoints in xz, extended by half thickness laterally
    def corners(x, z):
        return [(x - hz, y0 - hy, z - hx), (x + hz, y0 - hy, z - hx), (x + hz, y0 + hy, z - hx), (x - hz, y0 + hy, z - hx),
                (x - hz, y0 - hy, z + hx), (x + hz, y0 - hy, z + hx), (x + hz, y0 + hy, z + hx), (x - hz, y0 + hy, z + hx)]
    # For vertical segments thickness should be applied in x and y, not z.
    return (x0, z0, x1, z1, hx, hz, hy, y0)


def build_net_grid(halfw, z_bot, z_top, sag, dx, dz, t):
    """Woven-cord geometry: every vertical and horizontal strand is real 3D cord."""
    verts, faces = [], []
    def add_box_at(x, z, sx, sz):
        # box centered (x, y=0, z) with half extents sx, sz in x/z and t/2 in y
        hy = t * 0.5
        base = len(verts)
        pts = [(-sx, -hy, -sz), (sx, -hy, -sz), (sx, hy, -sz), (-sx, hy, -sz),
               (-sx, -hy, sz), (sx, -hy, sz), (sx, hy, sz), (-sx, hy, sz)]
        for (px, py, pz) in pts:
            verts.append((x + px, py, z + pz))
        b = base
        for f in [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]:
            faces.append(tuple(b + i for i in f))

    def top_at(x):
        return z_top - sag * (1.0 - (x / halfw) ** 2)

    xs = []
    n = int(round(2 * halfw / dx))
    for i in range(n + 1):
        x = -halfw + 2 * halfw * i / n
        xs.append(x)
    # vertical strands (piecewise 4 segments so they follow the sag curve smoothly)
    for x in xs:
        zt = top_at(x)
        segs = 5
        for k in range(segs):
            z0 = z_bot + (zt - z_bot) * k / segs
            z1 = z_bot + (zt - z_bot) * (k + 1) / segs
            add_box_at(x, (z0 + z1) * 0.5, t * 0.5, (z1 - z0) * 0.5 + 0.0002)
    # horizontal strands (follow sag, build segment boxes)
    h = z_top - z_bot
    m = int(round(h / dz))
    for j in range(1, m + 1):
        f = j / m
        for i in range(len(xs) - 1):
            x0, x1 = xs[i], xs[i + 1]
            z0 = z_bot + (top_at(x0) - z_bot) * f
            z1 = z_bot + (top_at(x1) - z_bot) * f
            zc = (z0 + z1) * 0.5
            add_box_at((x0 + x1) * 0.5, zc, (x1 - x0) * 0.5 + t * 0.15, t * 0.5 + abs(z1 - z0) * 0.5 + 0.0002)
    return verts, faces


def build_tape_strip(name, halfw, z_bot, z_top, sag, thickness, material, segs=96):
    """Thin canvas strip following sag, with front+back faces and UV across width/height."""
    verts, faces, uvs = [], [], []
    sag_top = lambda x: z_top - sag * (1.0 - (x / halfw) ** 2)
    sag_bot = lambda x: z_bot - sag * (1.0 - (x / halfw) ** 2)
    for i in range(segs + 1):
        x = -halfw + 2 * halfw * i / segs
        zt, zb = sag_top(x), sag_bot(x)
        # rounded lip: 4 verts around y thickness (front -y, back +y) x (top, bottom)
        verts += [(x, -thickness * 0.5, zb), (x, -thickness * 0.5, zt), (x, thickness * 0.5, zt), (x, thickness * 0.5, zb)]
        u = i / segs
        uvs += [(u, 0.0), (u, 1.0), (u, 1.0), (u, 0.0)]
    for i in range(segs):
        a = i * 4; b = (i + 1) * 4
        # front (-y) using verts 0,1 ; top 1,2 ; back 2,3 ; bottom 3,0
        faces += [(a + 0, a + 1, b + 1, b + 0), (a + 1, a + 2, b + 2, b + 1), (a + 2, a + 3, b + 3, b + 2), (a + 3, a + 0, b + 0, b + 3)]
    return mesh_obj(name, verts, faces, material, uvs, smooth_shade=True)


def build_table():
    clear()
    m_top = P("TableTop", (0.03, 0.20, 0.42), rough=0.50)
    m_frame = P("TableFrame", (0.035, 0.045, 0.045), metallic=0.45, rough=0.36)
    m_metal = P("Metal", (0.55, 0.57, 0.58), metallic=0.88, rough=0.28)
    m_chrome = P("Chrome", (0.86, 0.87, 0.88), metallic=1.0, rough=0.10)
    m_rubber = P("RubberDark", (0.022, 0.024, 0.026), rough=0.82)
    m_accent = P("Accent", (0.86, 0.67, 0.32), metallic=0.75, rough=0.28)
    m_plate = P("ApronPlate", (0.08, 0.18, 0.16), rough=0.42, metallic=0.25)
    m_netcord = P("NetCord", (0.045, 0.070, 0.060), rough=0.62)
    m_tape = P("NetTape", (0.92, 0.92, 0.88), rough=0.50)
    m_tapeplain = P("NetTapePlain", (0.88, 0.87, 0.82), rough=0.55)

    body_parts = []
    TOP_Y = 0.760
    TH = 0.028

    # ---------- top slab (official 2.74 x 1.525 m, rounded corners, precise top UV) ----------
    top = extrude_outline("TableTopSlab", rounded_rect(1.525, 2.74, 0.030, 10), TOP_Y - TH, TOP_Y,
                          material=m_frame, bevel=0.004, bevel_segments=3, plane='XY', smooth_angle=38)
    m_top_idx = assign_slot(top, m_top)
    me = top.data
    if not me.uv_layers: me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    for poly in me.polygons:
        if poly.normal.z > 0.85 and poly.center.z > TOP_Y - 0.008:
            poly.material_index = m_top_idx
            for li in poly.loop_indices:
                v = me.vertices[me.loops[li].vertex_index].co
                uv[li].uv = ((v.x + 0.7625) / 1.525, (v.y + 1.37) / 2.74)
        else:
            for li in poly.loop_indices:
                v = me.vertices[me.loops[li].vertex_index].co
                uv[li].uv = ((v.x + v.y * 0.3) * 0.6, v.z * 3.0)
    body_parts.append(top)
    # thin dark rubber edge banding under the top edge
    body_parts.append(box("EdgeBand", (1.535, 2.75, 0.010), loc=(0, 0, TOP_Y - TH - 0.004), material=m_frame, bevel=0.003, segments=2))

    # ---------- steel apron (perimeter frame) ----------
    AZ = 0.692
    AH = 0.060
    for sx in (-1, 1):
        body_parts.append(box("ApronSide", (0.036, 2.58, AH), loc=(sx * 0.715, 0, AZ), material=m_frame, bevel=0.006, segments=2))
        body_parts.append(box("ApronTrimS", (0.012, 2.60, 0.010), loc=(sx * 0.735, 0, AZ - AH * 0.5 - 0.002), material=m_metal, bevel=0.002))
        body_parts.append(box("ApronGoldS", (0.006, 2.58, 0.004), loc=(sx * 0.734, 0, AZ + AH * 0.5 - 0.006), material=m_accent, bevel=0.001))
    for sy in (-1, 1):
        body_parts.append(box("ApronEnd", (1.42, 0.036, AH), loc=(0, sy * 1.320, AZ), material=m_frame, bevel=0.006, segments=2))
        body_parts.append(box("ApronTrimE", (1.46, 0.012, 0.010), loc=(0, sy * 1.340, AZ - AH * 0.5 - 0.002), material=m_metal, bevel=0.002))
        body_parts.append(box("ApronGoldE", (1.44, 0.006, 0.004), loc=(0, sy * 1.340, AZ + AH * 0.5 - 0.006), material=m_accent, bevel=0.001))
    # rubber top edge guard under the table edge
    body_parts.append(box("ApronSeal", (1.46, 2.64, 0.016), loc=(0, 0, TOP_Y - TH - 0.010), material=m_rubber, bevel=0.004))

    # ---------- leg assemblies (telescoping, locking casters) ----------
    legs = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            lx, ly = sx * 0.600, sy * 1.090
            legs.append((lx, ly))
            # upper powder-coated column
            body_parts.append(box("LegUpper", (0.052, 0.052, 0.330), loc=(lx, ly, 0.492), material=m_frame, bevel=0.007, segments=2))
            # gusset to apron
            body_parts.append(box("LegGusset", (0.100, 0.090, 0.036), loc=(lx, ly, 0.652), material=m_metal, bevel=0.007, segments=2))
            body_parts.append(box("LegGussetPlate", (0.070, 0.180, 0.020), loc=(lx, ly, 0.642), material=m_frame, bevel=0.005))
            # lower chrome telescoping tube
            body_parts.append(box("LegInner", (0.038, 0.038, 0.195), loc=(lx, ly, 0.240), material=m_chrome, bevel=0.005, segments=2))
            # height lock collar + knob
            body_parts.append(box("LegCollar", (0.070, 0.070, 0.032), loc=(lx, ly, 0.336), material=m_metal, bevel=0.008, segments=2))
            body_parts.append(cylinder("LegKnob", 0.013, 0.036, loc=(lx + sx * 0.044, ly, 0.336), rot=(0, math.radians(90), 0), material=m_rubber, verts=20, bevel=0.003))
            # caster swivel head + fork
            body_parts.append(cylinder("CasterSwivel", 0.034, 0.022, loc=(lx, ly, 0.128), material=m_metal, verts=24, bevel=0.004))
            body_parts.append(box("CasterForkTop", (0.058, 0.070, 0.020), loc=(lx, ly, 0.110), material=m_metal, bevel=0.004))
            for oy in (-0.030, 0.030):
                body_parts.append(box("CasterFork", (0.014, 0.010, 0.070), loc=(lx, ly + oy, 0.070), material=m_metal, bevel=0.003))
            # wheel (axis along X)
            body_parts.append(cylinder("Wheel", 0.055, 0.040, loc=(lx, ly, 0.055), rot=(0, math.radians(90), 0), material=m_rubber, verts=32, bevel=0.008))
            body_parts.append(cylinder("WheelHub", 0.023, 0.046, loc=(lx, ly, 0.055), rot=(0, math.radians(90), 0), material=m_chrome, verts=24, bevel=0.003))
            body_parts.append(cylinder("WheelAxle", 0.009, 0.080, loc=(lx, ly, 0.055), rot=(0, math.radians(90), 0), material=m_metal, verts=16))
            # brake lever
            body_parts.append(box("BrakeLever", (0.034, 0.028, 0.010), loc=(lx + sx * 0.026, ly - 0.050, 0.108), rot=(math.radians(-22), 0, 0), material=m_rubber, bevel=0.003))

    # ---------- undercarriage ----------
    RZ = 0.262
    for sx in (-1, 1):
        body_parts.append(box("SideRail", (0.040, 2.180, 0.040), loc=(sx * 0.600, 0, RZ), material=m_frame, bevel=0.007, segments=2))
    for sy in (-1, 1):
        body_parts.append(box("EndRail", (1.200, 0.040, 0.040), loc=(0, sy * 1.090, RZ), material=m_frame, bevel=0.007, segments=2))
        for sx in (-1, 1):
            body_parts.append(box_between("BraceDiag", (sx * 0.600, sy * 1.090, 0.470), (sx * 0.060, sy * 1.090, RZ), 0.026, 0.026, m_frame, bevel=0.005))
            body_parts.append(box_between("BraceEnd", (sx * 0.600, sy * 1.090, RZ), (sx * 0.600, sy * 0.260, RZ), 0.022, 0.022, m_metal, bevel=0.004))
    body_parts.append(box("CenterSpine", (0.040, 2.180, 0.040), loc=(0, 0, RZ), material=m_frame, bevel=0.007, segments=2))
    for sy in (-1, 1):
        for sx in (-1, 1):
            body_parts.append(box_between("BraceLong", (sx * 0.600, sy * 1.090, 0.470), (0.0, sy * 0.12, RZ), 0.022, 0.022, m_metal, bevel=0.004))

    # ---------- net posts & clamps ----------
    halfw_net = 0.915
    net_z_bot = 0.762
    net_sag = 0.0025
    net_top = 0.8970
    for sx in (-1, 1):
        px = sx * halfw_net
        # clamp body on table edge
        body_parts.append(box("NetClamp", (0.095, 0.064, 0.052), loc=(sx * 0.765, 0.0, 0.748), material=m_frame, bevel=0.008, segments=2))
        body_parts.append(box("NetClampJaw", (0.060, 0.092, 0.018), loc=(sx * 0.764, 0.0, 0.800), material=m_metal, bevel=0.005))
        body_parts.append(cylinder("ClampKnob", 0.016, 0.040, loc=(sx * 0.765, -0.052, 0.762), rot=(math.radians(90), 0, 0), material=m_rubber, verts=24, bevel=0.004))
        body_parts.append(cylinder("ClampKnob2", 0.016, 0.040, loc=(sx * 0.765, 0.052, 0.762), rot=(math.radians(90), 0, 0), material=m_rubber, verts=24, bevel=0.004))
        # post arm out to post
        body_parts.append(box("PostArm", (0.105, 0.026, 0.026), loc=(sx * 0.870, 0.0, 0.812), material=m_chrome, bevel=0.006))
        # vertical post
        body_parts.append(cylinder("NetPost", 0.0105, 0.200, loc=(px, 0.0, 0.842), material=m_chrome, verts=28, bevel=0.002))
        body_parts.append(cylinder("PostCap", 0.0175, 0.024, loc=(px, 0.0, 0.952), material=m_metal, verts=28, bevel=0.004))
        body_parts.append(cylinder("PostCapTop", 0.012, 0.012, loc=(px, 0.0, 0.968), material=m_accent, verts=24, bevel=0.003))
        # small hook ring below cap
        body_parts.append(cylinder("PostCollar", 0.014, 0.018, loc=(px, 0.0, 0.905), material=m_metal, verts=24, bevel=0.003))
        # tension cord from post top to net tape edge
        body_parts.append(cyl_between("NetCordTop", (px, 0.0, 0.9125 - net_sag * 0.02), (sx * (halfw_net - 0.012), 0.0, 0.9125 - net_sag * 0.01), 0.0032, m_tapeplain, verts=10))
        body_parts.append(cyl_between("NetCordBot", (px, 0.0, 0.766), (sx * (halfw_net - 0.012), 0.0, 0.766), 0.0034, m_tapeplain, verts=10))

    # ---------- net geometry (separate objects for runtime ripple) ----------
    # object origin at net centre so runtime shake looks natural
    # cord top follows the sag and tucks 2 mm under the canvas top band
    nv, nf = build_net_grid(halfw_net - 0.012, net_z_bot + 0.008, net_top - 0.0008 + 0.0020, net_sag, 0.0185, 0.0140, 0.0019)
    net = mesh_obj("NetMesh", nv, nf, m_netcord)
    # shift mesh data so pivot is at net centre, set object loc
    for v in net.data.vertices: v.co.z -= 0.835
    net.location = (0, 0, 0.835)
    tape = build_tape_strip("NetTapeMesh", halfw_net - 0.010, net_top - 0.0008, 0.9125, net_sag, 0.0050, m_tape, segs=80)
    for v in tape.data.vertices: v.co.z -= 0.835
    tape.location = (0, 0, 0.835)
    # fix UV V so image upright: our mesh uses v 0..1 bottom->top, good.
    bottom = build_tape_strip("NetBottomMesh", halfw_net - 0.010, 0.7615, 0.7715, net_sag, 0.0044, m_tapeplain, segs=80)
    for v in bottom.data.vertices: v.co.z -= 0.835
    bottom.location = (0, 0, 0.835)
    # parent tapes under net root so a single shake moves the whole net
    bpy.context.view_layer.update()
    for o in (tape, bottom):
        o.parent = net
        o.matrix_parent_inverse = net.matrix_world.inverted()

    # ---------- apron branding plates (separate textured quads) ----------
    plates = []
    for name, sy in (("ApronPlateNear", 1), ("ApronPlateFar", -1)):
        y = sy * 1.3490
        w, h = 0.76, 0.150
        zc = AZ + 0.001
        # winding so normal faces outward (+Y for near, -Y for far)
        if sy > 0:
            verts = [(-w / 2, y, zc - h / 2), (w / 2, y, zc - h / 2), (w / 2, y, zc + h / 2), (-w / 2, y, zc + h / 2)]
        else:
            verts = [(w / 2, y, zc - h / 2), (-w / 2, y, zc - h / 2), (-w / 2, y, zc + h / 2), (w / 2, y, zc + h / 2)]
        # UVs: viewer's bottom-right corner is (u=1, v=0) so the plaque reads upright from each end
        uvs = [(1, 0), (0, 0), (0, 1), (1, 1)]
        faces = [(0, 1, 2, 3)]
        p = mesh_obj(name, verts, faces, m_plate, uvs)
        # ensure normal faces outward
        me = p.data
        if me.polygons[0].normal.y * sy < 0:
            me.flip_normals()
        plates.append(p)

    # join table body
    body = join_objects("TableBody", body_parts)
    set_origin_world(body, (0, 0, 0))
    activate(net)
    bpy.ops.object.select_all(action='DESELECT')
    for o in [body, net, tape, bottom] + plates: o.select_set(True)
    bpy.context.view_layer.objects.active = body
    export_fbx(os.path.join(MODEL_OUT, "table.fbx"), [body, net, tape, bottom] + plates)


# ======================================================================
# 2. PADDLE  (origin = centre of handle grip; blade extends +Z in Blender -> +Y in Unity)
# ======================================================================
def build_paddle():
    clear()
    m_wood = P("BladeWood", (0.72, 0.52, 0.32), rough=0.52)
    m_rf = P("RubberFront", (0.72, 0.08, 0.10), rough=0.55)
    m_rb = P("RubberBack", (0.04, 0.04, 0.045), rough=0.58)
    m_handle = P("HandleWood", (0.42, 0.25, 0.12), rough=0.42)
    m_accent = P("HandleAccent", (0.12, 0.55, 0.65), metallic=0.35, rough=0.32)
    m_dark = P("HandleDark", (0.035, 0.038, 0.042), rough=0.55)

    objs = []
    # blade geometry: origin grip at z=0; blade from z~0.050 to 0.218
    zc = 0.134
    hw, hh = 0.0760, 0.0840
    n = 76
    outline = []
    for i in range(n):
        a = 2 * math.pi * i / n
        c, s = math.cos(a), math.sin(a)
        x = hw * math.copysign(abs(c) ** (2.0 / 2.42), c)
        z = hh * math.copysign(abs(s) ** (2.0 / 2.42), s)
        # slightly narrower at very top, subtly wider mid-low sweet spot
        if z > 0: x *= (1.0 - 0.075 * (z / hh))
        if s < 0: z *= 0.97
        outline.append((x, zc + z))
    # bounds for planar UV
    xs = [p[0] for p in outline]; zs = [p[1] for p in outline]
    xmin, xmax, zmin, zmax = min(xs), max(xs), min(zs), max(zs)

    CORE_HALF = 0.0027
    RUB = 0.0021
    core = extrude_outline("BladeCore", outline, -CORE_HALF, CORE_HALF, material=m_wood, bevel=0.0008, bevel_segments=2, plane='XZ', smooth_angle=40)
    planar_uv_rect(core, 0, 2, xmin, xmax, zmin, zmax)
    objs.append(core)

    # front rubber: Blender -Y side => Unity +Z (opponent-facing / forehand side)
    front = extrude_outline("RubberFrontMesh", outline, -CORE_HALF - RUB, -CORE_HALF, material=m_rf, bevel=0.0007, bevel_segments=2, plane='XZ', smooth_angle=40)
    # inset rubber very slightly so a crisp 0.5mm wood edge peeks out (realistic cut sheet)
    for v in front.data.vertices:
        v.co.x *= 0.992
        v.co.z = zc + (v.co.z - zc) * 0.992
    planar_uv_rect(front, 0, 2, xmin, xmax, zmin, zmax)
    objs.append(front)

    # back rubber: Blender +Y side => Unity -Z (what the player sees in first person)
    back = extrude_outline("RubberBackMesh", outline, CORE_HALF, CORE_HALF + RUB, material=m_rb, bevel=0.0007, bevel_segments=2, plane='XZ', smooth_angle=40)
    for v in back.data.vertices:
        v.co.x *= 0.992
        v.co.z = zc + (v.co.z - zc) * 0.992
    planar_uv_rect(back, 0, 2, xmin, xmax, zmin, zmax, flip_u=True)
    objs.append(back)

    # lenticular wood plies in the core edge: three slim core layers (outer dark plies, light centre)
    # (visual edge detail; adds two thin rims visible around the blade edge)
    for (y0, y1, nm) in [(-CORE_HALF - 0.00015, -CORE_HALF + 0.0007, "PlyOuterF"), (CORE_HALF - 0.0007, CORE_HALF + 0.00015, "PlyOuterB")]:
        ply = extrude_outline(nm, outline, y0, y1, material=m_handle, bevel=0.0, plane='XZ', smooth_angle=40)
        for v in ply.data.vertices:
            v.co.x *= 0.997; v.co.z = zc + (v.co.z - zc) * 0.997
        planar_uv_rect(ply, 0, 2, xmin, xmax, zmin, zmax)
        objs.append(ply)

    # ---------- handle (lofted ergonomic flared shape, passes INTO the blade collar) ----------
    # rings: (z, half-width x, half-thickness y)
    rings = [
        (-0.0600, 0.0178, 0.0126),
        (-0.0535, 0.0192, 0.0134),
        (-0.0450, 0.0182, 0.0130),
        (-0.0250, 0.0157, 0.0119),
        ( 0.0000, 0.0150, 0.0116),
        ( 0.0220, 0.0156, 0.0120),
        ( 0.0380, 0.0172, 0.0129),
        ( 0.0500, 0.0192, 0.0140),
        ( 0.0580, 0.0212, 0.0150),
        ( 0.0660, 0.0210, 0.0148),
        ( 0.0740, 0.0192, 0.0135),
    ]
    seg = 32
    verts, faces, uvs = [], [], []
    for ri, (z, rx, ry) in enumerate(rings):
        pts = superellipse(0, 0, rx, ry, seg, 2.75)
        for (px, py) in pts:
            verts.append((px, py, z))
    for ri in range(len(rings) - 1):
        for i in range(seg):
            j = (i + 1) % seg
            a = ri * seg + i; b = ri * seg + j; c = (ri + 1) * seg + j; d = (ri + 1) * seg + i
            faces.append((a, b, c, d))
    faces.append(tuple(reversed(range(seg))))  # bottom cap
    faces.append(tuple(range((len(rings) - 1) * seg, len(rings) * seg)))  # top cap
    handle = mesh_obj("HandleMesh", verts, faces, m_handle)
    # clean planar UV along z so wood grain runs up the handle
    planar_uv_rect(handle, 0, 2, -0.022, 0.022, -0.062, 0.076)
    # smooth shading + subdivision-ish look via bevel? rings already smooth (32 seg)
    for poly in handle.data.polygons: poly.use_smooth = True
    # weighted normals keep caps flat-ish
    activate(handle)
    try:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(48))
    except Exception:
        pass
    objs.append(handle)

    # butt cap (dark) slightly larger than handle base
    cap_pts = superellipse(0, 0, 0.0192, 0.0138, 32, 2.75)
    cap = extrude_outline("ButtCap", cap_pts, -0.0665, -0.0585, material=m_dark, bevel=0.0022, bevel_segments=3, plane='XY', smooth_angle=40)
    objs.append(cap)
    # accent lens inlay on the butt cap (visible from below / angled views)
    inlay = extrude_outline("ButtInlay", superellipse(0, 0, 0.0080, 0.0032, 24, 2.2), -0.0675, -0.0655, material=m_accent, bevel=0.0010, bevel_segments=2, plane='XY', smooth_angle=40)
    objs.append(inlay)

    # collar / ferrule wrapping the blade-handle junction (closes the seam completely)
    collar_pts = superellipse(0, 0, 0.0232, 0.0166, 32, 2.9)
    collar = extrude_outline("Collar", collar_pts, 0.0535, 0.0690, material=m_accent, bevel=0.0020, bevel_segments=3, plane='XY', smooth_angle=40)
    objs.append(collar)
    # dark thin spacer rings just below/above collar for a crafted look
    for zc0, zc1 in ((0.0500, 0.0538), (0.0688, 0.0722)):
        rp = extrude_outline("CollarTrim", superellipse(0, 0, 0.0220, 0.0157, 32, 2.9), zc0, zc1, material=m_dark, bevel=0.0010, bevel_segments=2, plane='XY', smooth_angle=40)
        objs.append(rp)

    # twin accent grip stripes on front/back handle faces (sit flush into handle surface)
    for sy in (-1, 1):
        yy = sy * 0.0124
        st = box("GripStripe", (0.0040, 0.0022, 0.075), loc=(0.0, yy, -0.006), material=m_accent, bevel=0.0008, segments=2)
        objs.append(st)

    # small metal badge near handle top front/back (lens shaped)
    badge = extrude_outline("HandleBadge", superellipse(0, 0, 0.0062, 0.0062, 20, 2.0), -0.0009, 0.0009, material=m_dark, bevel=0.0005, plane='XZ', smooth_angle=40)
    # orient badge onto back face of handle around z=-0.020, y=+0.0119
    # (small round pin; keep subtle)
    bpy.data.objects.remove(badge, do_unlink=True)

    paddle = join_objects("Paddle", objs)
    set_origin_world(paddle, (0, 0, 0))
    export_fbx(os.path.join(MODEL_OUT, "paddle.fbx"), [paddle])


# ======================================================================
# 3. BALL
# ======================================================================
def build_ball():
    clear()
    m_ball = P("Ball", (0.97, 0.96, 0.92), rough=0.36)
    b = uv_sphere("Ball", 0.024, material=m_ball, segments=64, rings=32)
    # align poles to left/right so UV seam runs around the equator
    b.rotation_euler = (math.radians(90), 0, 0)
    activate(b)
    bpy.ops.object.transform_apply(rotation=True)
    bpy.ops.object.shade_smooth()
    set_origin_world(b, (0, 0, 0))
    export_fbx(os.path.join(MODEL_OUT, "ball.fbx"), [b])


if __name__ == "__main__":
    build_table()
    build_paddle()
    build_ball()
    print("HERO ASSETS DONE")
