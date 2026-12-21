"""Shared helpers for the Table Tennis Choppers Blender asset pipeline (Blender 5.x)."""
import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix, Euler

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MODEL_OUT = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Models")
ART_OUT = os.path.join(ROOT, "ArtSource", "renders")


def ensure_dirs():
    os.makedirs(MODEL_OUT, exist_ok=True)
    os.makedirs(ART_OUT, exist_ok=True)


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for block in (bpy.data.meshes, bpy.data.materials, bpy.data.curves, bpy.data.objects):
        for b in list(block):
            if b.users == 0:
                block.remove(b)


def mat(name, color=(0.8, 0.8, 0.8), metallic=0.0, rough=0.5, emission=None, emit_strength=2.0, alpha=1.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*color, 1.0)
    b.inputs["Metallic"].default_value = metallic
    b.inputs["Roughness"].default_value = rough
    if alpha < 1.0:
        b.inputs["Alpha"].default_value = alpha
        try:
            m.surface_render_method = 'BLENDED'
        except Exception:
            pass
    if emission is not None:
        b.inputs["Emission Color"].default_value = (*emission, 1.0)
        b.inputs["Emission Strength"].default_value = emit_strength
    return m


def activate(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def smooth(obj, angle=35.0):
    activate(obj)
    try:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))
    except Exception:
        for p in obj.data.polygons:
            p.use_smooth = True


def apply_mods(obj):
    activate(obj)
    for m in list(obj.modifiers):
        try:
            bpy.ops.object.modifier_apply(modifier=m.name)
        except Exception as e:
            print("modifier apply failed", m.name, e)


def set_material(obj, material):
    obj.data.materials.clear()
    obj.data.materials.append(material)


def link(obj):
    bpy.context.collection.objects.link(obj)
    return obj


def box(name, size, loc=(0, 0, 0), rot=(0, 0, 0), material=None, bevel=0.0, segments=2, angle=40.0, smooth_shade=True, apply=True):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if material:
        set_material(o, material)
    if bevel > 0:
        m = o.modifiers.new("Bevel", 'BEVEL')
        m.width = bevel
        m.segments = segments
        m.limit_method = 'ANGLE'
        m.angle_limit = math.radians(angle)
        if apply:
            apply_mods(o)
    if smooth_shade:
        smooth(o, 45)
    return o


def cylinder(name, radius, depth, loc=(0, 0, 0), rot=(0, 0, 0), material=None, verts=32, bevel=0.0, smooth_shade=True):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    if material:
        set_material(o, material)
    if bevel > 0:
        m = o.modifiers.new("Bevel", 'BEVEL')
        m.width = bevel
        m.segments = 2
        m.limit_method = 'ANGLE'
        apply_mods(o)
    if smooth_shade:
        smooth(o, 45)
    return o


def uv_sphere(name, radius, loc=(0, 0, 0), material=None, segments=32, rings=16, smooth_shade=True):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius, location=loc)
    o = bpy.context.active_object
    o.name = name
    if material:
        set_material(o, material)
    for p in o.data.polygons:
        p.use_smooth = True
    if smooth_shade:
        smooth(o, 60)
    return o


def lathe(name, profile, segments=48, material=None, loc=(0, 0, 0), smooth_shade=True):
    """profile: list of (radius, z) bottom to top. radius 0 collapses to a pole."""
    verts = []
    faces = []
    n = segments
    ring_start = []
    for (r, z) in profile:
        if abs(r) < 1e-7:
            ring_start.append(len(verts))
            verts.append((0.0, 0.0, z))
        else:
            ring_start.append(len(verts))
            for i in range(n):
                a = 2 * math.pi * i / n
                verts.append((r * math.cos(a), r * math.sin(a), z))
    # connect rings
    rings = []
    for idx, (r, z) in enumerate(profile):
        if abs(r) < 1e-7:
            rings.append(("p", ring_start[idx]))
        else:
            rings.append(("r", ring_start[idx]))
    for k in range(len(profile) - 1):
        ta, ia = rings[k]
        tb, ib = rings[k + 1]
        if ta == "r" and tb == "r":
            for i in range(n):
                j = (i + 1) % n
                faces.append((ia + i, ia + j, ib + j, ib + i))
        elif ta == "p" and tb == "r":
            for i in range(n):
                j = (i + 1) % n
                faces.append((ia, ib + j, ib + i))
        elif ta == "r" and tb == "p":
            for i in range(n):
                j = (i + 1) % n
                faces.append((ia + i, ia + j, ib))
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    o = link(bpy.data.objects.new(name, me))
    o.location = loc
    if material:
        set_material(o, material)
    # recalc normals
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    if smooth_shade:
        smooth(o, 55)
    return o


def superellipse(cx, cy, rx, ry, n=32, power=2.0):
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        c, s = math.cos(a), math.sin(a)
        x = cx + rx * math.copysign(abs(c) ** (2.0 / power), c)
        y = cy + ry * math.copysign(abs(s) ** (2.0 / power), s)
        pts.append((x, y))
    return pts


def extrude_outline(name, pts2d, y0, y1, material=None, bevel=0.0, bevel_segments=2, plane='XZ', smooth_angle=40.0):
    """Extrude a closed 2D outline along Y between y0 and y1 (plane XZ: pts are (x,z)).
    plane XY: pts are (x,y), extrude along Z between y0,y1 (treated as z0,z1)."""
    verts = []
    n = len(pts2d)
    if plane == 'XZ':
        for p in pts2d:
            verts.append((p[0], y0, p[1]))
        for p in pts2d:
            verts.append((p[0], y1, p[1]))
    else:
        for p in pts2d:
            verts.append((p[0], p[1], y0))
        for p in pts2d:
            verts.append((p[0], p[1], y1))
    faces = []
    faces.append(tuple(range(n)))  # y0 cap
    faces.append(tuple(reversed(range(n, 2 * n))))  # y1 cap
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, j, n + j, n + i))
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    o = link(bpy.data.objects.new(name, me))
    if material:
        set_material(o, material)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    if bevel > 0:
        m = o.modifiers.new("Bevel", 'BEVEL')
        m.width = bevel
        m.segments = bevel_segments
        m.limit_method = 'ANGLE'
        m.angle_limit = math.radians(50)
        apply_mods(o)
    if smooth_angle is not None:
        smooth(o, smooth_angle)
    return o


def join_objects(name, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    return o


def export_fbx(path, objects=None, apply_modifiers=True):
    ensure_dirs()
    bpy.ops.object.select_all(action='DESELECT')
    if objects is None:
        objects = [o for o in bpy.context.scene.objects if o.type in ('MESH', 'EMPTY')]
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        object_types={'MESH', 'EMPTY'},
        use_mesh_modifiers=apply_modifiers,
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        bake_anim=False,
        path_mode='AUTO',
    )
    print("EXPORTED", path, len(objects), "objects")


def cyl_between(name, p0, p1, radius, material, verts=16, bevel=0.0):
    p0 = Vector(p0)
    p1 = Vector(p1)
    d = p1 - p0
    length = d.length
    mid = (p0 + p1) * 0.5
    rot = d.to_track_quat('Z', 'Y').to_euler()
    return cylinder(name, radius, length, loc=mid, rot=rot, material=material, verts=verts, bevel=bevel)


def box_between(name, p0, p1, width, depth, material, bevel=0.0):
    """Square-section beam between two points (long axis = local Z)."""
    p0 = Vector(p0)
    p1 = Vector(p1)
    d = p1 - p0
    length = d.length
    mid = (p0 + p1) * 0.5
    rot = d.to_track_quat('Z', 'Y').to_euler()
    return box(name, (width, depth, length), loc=mid, rot=rot, material=material, bevel=bevel)


def planar_uv(obj, axis='Y', minv=None, maxv=None, offset=0.0):
    """Simple planar UV projection on world/local coordinates."""
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    for poly in me.polygons:
        for li in poly.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            if axis == 'Y':  # XZ plane
                a, b = v.x, v.z
            elif axis == 'Z':  # XY plane
                a, b = v.x, v.y
            else:
                a, b = v.y, v.z
            uv[li].uv = (a + offset, b)
