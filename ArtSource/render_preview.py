"""Quick look-dev preview of the assembled athlete rig (Blender headless)."""
import bpy
import math
import os
import sys
from mathutils import Vector, Quaternion, Euler

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from blender_common import MODEL_OUT, ART_OUT

UP = Vector((0, 0, 1))
DOWN = Vector((0, 0, -1))


def import_part(rel):
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(MODEL_OUT, rel))
    new = [o for o in bpy.context.scene.objects if o not in before and o.type == 'MESH']
    return new[0]


def aim_down(obj, direction):
    q = DOWN.rotation_difference(Vector(direction).normalized())
    obj.rotation_mode = 'QUATERNION'
    obj.rotation_quaternion = q


def solve_two_bone(S, T, l1, l2, pole):
    S = Vector(S); T = Vector(T); pole = Vector(pole)
    d = T - S
    dist = max(0.0001, min(d.length, l1 + l2 - 0.001))
    dirv = d.normalized()
    a = (l1 * l1 - l2 * l2 + dist * dist) / (2 * dist)
    h = math.sqrt(max(0.0, l1 * l1 - a * a))
    perp = pole - dirv * pole.dot(dirv)
    if perp.length < 1e-5:
        perp = Vector((1, 0, 0))
    perp.normalize()
    elbow = S + dirv * a + perp * h
    wrist = S + dirv * dist
    return elbow, wrist


def build_preview(pose="ready", hair="hair_spiky"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    # aesthetic materials for preview (override imported placeholder materials by name)
    palettes = {
        "Skin": ((0.72, 0.46, 0.30, 1), 0.0, 0.5), "Jersey": ((0.02, 0.55, 0.88, 1), 0.0, 0.65),
        "Shorts": ((0.03, 0.05, 0.12, 1), 0.0, 0.7), "Trim": ((0.95, 0.97, 1, 1), 0.0, 0.55),
        "Accent": ((1.0, 0.72, 0.08, 1), 0.1, 0.35), "Hair": ((0.035, 0.025, 0.02, 1), 0.0, 0.4),
        "Shoe": ((0.08, 0.10, 0.16, 1), 0.0, 0.5), "Sole": ((0.93, 0.93, 0.95, 1), 0.0, 0.5),
        "Sock": ((0.96, 0.97, 0.99, 1), 0.0, 0.8), "EyeWhite": ((0.98, 0.98, 0.97, 1), 0.0, 0.2),
        "EyeDark": ((0.06, 0.035, 0.02, 1), 0.0, 0.15), "Mouth": ((0.42, 0.12, 0.12, 1), 0.0, 0.5),
        "TableTop": ((0.015, 0.10, 0.30, 1), 0.0, 0.4), "TableFrame": ((0.03, 0.04, 0.07, 1), 0.5, 0.35),
        "Metal": ((0.6, 0.63, 0.68, 1), 0.9, 0.25), "Chrome": ((0.85, 0.87, 0.9, 1), 1.0, 0.12),
        "RubberDark": ((0.025, 0.027, 0.03, 1), 0.0, 0.8), "RubberFront": ((0.8, 0.03, 0.05, 1), 0.0, 0.65),
        "RubberBack": ((0.025, 0.025, 0.03, 1), 0.0, 0.65), "BladeWood": ((0.55, 0.38, 0.2, 1), 0.0, 0.5),
        "HandleWood": ((0.58, 0.36, 0.19, 1), 0.0, 0.4), "HandleAccent": ((0.05, 0.72, 0.95, 1), 0.2, 0.3),
        "HandleDark": ((0.06, 0.065, 0.08, 1), 0.0, 0.5), "Ball": ((0.98, 0.97, 0.93, 1), 0.0, 0.35),
    }
    def fix_materials():
        for m in bpy.data.materials:
            key = m.name.split('.')[0]
            if key in palettes:
                col, met, rough = palettes[key]
                m.use_nodes = True
                b = m.node_tree.nodes.get("Principled BSDF")
                b.inputs["Base Color"].default_value = col
                b.inputs["Metallic"].default_value = met
                b.inputs["Roughness"].default_value = rough
    fix_materials()

    parts = {n: import_part("parts/" + n + ".fbx") for n in
             ["pelvis", "torso", "head", "upper_arm", "forearm", "hand", "thigh", "shin", "shoe"]}
    hair_o = import_part("parts/" + hair + ".fbx")
    paddle = import_part("paddle.fbx")
    fix_materials()

    pelvis_z = 0.915
    pelvis = parts["pelvis"]; pelvis.location = (0, 0, pelvis_z)
    torso = parts["torso"]; torso.location = (0, 0, pelvis_z + 0.090)
    torso.rotation_euler = (math.radians(12), 0, math.radians(-6))
    bpy.context.view_layer.update()

    def torso_pt(local):
        return Vector(torso.location) + torso.rotation_euler.to_matrix() @ Vector(local)

    # head
    head = parts["head"]
    head.location = torso_pt((0, 0.005, 0.452))
    head.rotation_euler = (math.radians(-4), 0, math.radians(8))
    hair_o.location = head.location
    hair_o.rotation_euler = head.rotation_euler

    # right-handed: paddle hand on character's right (-X)
    grip = Vector((-0.34, -0.50, 1.20)) if pose == "ready" else Vector((-0.15, -0.38, 1.38))
    # the grip center is 0.05 below the wrist along the hand axis; wrist target approximated
    armR_col = (-1, 0, 0)
    for side, sx, target, pole in [
        ("R", -1, grip + Vector((0.07, 0.12, 0.06)), Vector((-1.2, 0.4, -0.45))),
        ("L", 1, Vector((0.33, -0.20, 1.12)), Vector((1.0, 0.5, -0.3))),
    ]:
        S = torso_pt((sx * 0.203, 0.0, 0.365))
        elbow, wrist = solve_two_bone(S, target, 0.30, 0.27, pole)
        ua = parts["upper_arm"]; fa = parts["forearm"]; ha = parts["hand"]
        for o in (ua, fa, ha):
            o.location = (0, 0, 0)
        ua.location = S; aim_down(ua, elbow - S)
        fa.location = elbow; aim_down(fa, wrist - elbow)
        ha.location = wrist; aim_down(ha, wrist - elbow)
        if side == "R":
            # paddle: handle at the hand grip, blade continues along the hand direction
            hand_dir = (wrist - elbow).normalized()
            grip_pos = wrist + hand_dir * 0.048
            paddle.location = grip_pos
            zaxis = hand_dir.normalized()
            n = Vector((-0.45, -0.80, 0.35))
            n = (n - zaxis * n.dot(zaxis)).normalized()
            yaxis = -n
            xaxis = yaxis.cross(zaxis).normalized()
            from mathutils import Matrix
            mat3 = Matrix((xaxis, yaxis, zaxis)).transposed()
            paddle.rotation_mode = 'QUATERNION'
            paddle.rotation_quaternion = mat3.to_quaternion()

    # legs via IK
    for side, sx, ankle, pole in [
        ("R", -1, Vector((-0.20, 0.12, 0.095)), Vector((0.1, -1, 0.4))),
        ("L", 1, Vector((0.22, -0.16, 0.095)), Vector((-0.1, -1, 0.4))),
    ]:
        hip = Vector((sx * 0.098, 0.0, pelvis_z - 0.035))
        knee, ankle_solved = solve_two_bone(hip, ankle, 0.45, 0.45, pole)
        th = parts["thigh"]; sh = parts["shin"]; so = parts["shoe"]
        th.location = hip; aim_down(th, knee - hip)
        sh.location = knee; aim_down(sh, ankle_solved - knee)
        so.location = ankle_solved
        so.rotation_euler = (0, 0, math.radians(sx * -10))

    # pivot for back view
    rig_root = bpy.data.objects.new("RigRoot", None)
    bpy.context.collection.objects.link(rig_root)
    for o in list(bpy.context.scene.objects):
        if o is not rig_root and o.parent is None and o.type == 'MESH':
            o.parent = rig_root
    return rig_root, paddle


def setup_scene(cam_pos, cam_target, lens=62, res=(900, 1100)):
    scene = bpy.context.scene
    try:
        scene.render.engine = 'BLENDER_EEVEE_NEXT'
    except Exception:
        scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x, scene.render.resolution_y = res
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = False
    try:
        scene.eevee.taa_render_samples = 32
    except Exception:
        pass
    world = bpy.data.worlds.new("W"); scene.world = world; world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.035, 0.045, 0.075, 1)
    bg.inputs[1].default_value = 0.7

    # floor disc
    bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 0, 0))
    floor = bpy.context.active_object
    m = bpy.data.materials.new("FloorMat"); m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (0.04, 0.06, 0.11, 1)
    b.inputs["Roughness"].default_value = 0.28
    floor.data.materials.append(m)

    def area(name, loc, energy, color, size, target=(0, 0, 1.1)):
        ld = bpy.data.lights.new(name, 'AREA'); ld.energy = energy; ld.color = color; ld.size = size
        lo = bpy.data.objects.new(name, ld); bpy.context.collection.objects.link(lo)
        lo.location = loc
        d = Vector(target) - Vector(loc)
        lo.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    area("Key", (-2.5, -3.5, 3.6), 700, (1.0, 0.93, 0.85), 3.0)
    area("Fill", (3.0, -2.5, 2.2), 330, (0.55, 0.75, 1.0), 3.5)
    area("Rim", (1.0, 3.2, 3.0), 900, (1.0, 0.55, 0.25), 2.2)
    area("Rim2", (-2.5, 2.0, 2.5), 500, (0.25, 0.75, 1.0), 2.0)

    cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = lens
    cam = bpy.data.objects.new("Cam", cam_data); bpy.context.collection.objects.link(cam)
    cam.location = cam_pos
    d = Vector(cam_target) - Vector(cam_pos)
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    return scene


def render(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("RENDERED", path)


if __name__ == "__main__":
    os.makedirs(ART_OUT, exist_ok=True)
    root, paddle = build_preview("ready")
    scene = setup_scene((1.55, -4.3, 1.65), (0, -0.1, 1.0), lens=68)
    render(os.path.join(ART_OUT, "preview_athlete_front.png"))

    # portrait
    scene.camera.location = (0.50, -1.45, 1.70)
    d = Vector((0, -0.08, 1.54)) - Vector(scene.camera.location)
    scene.camera.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    scene.camera.data.lens = 75
    render(os.path.join(ART_OUT, "preview_athlete_portrait.png"))

    # back view
    root.rotation_euler = (0, 0, math.radians(180))
    root.location = (0, -0.25, 0)
    scene.camera.data.lens = 62
    scene.camera.location = (1.5, -4.2, 1.65)
    d = Vector((0, 0.15, 1.05)) - Vector(scene.camera.location)
    scene.camera.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    render(os.path.join(ART_OUT, "preview_athlete_back.png"))
