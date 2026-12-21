"""Render crisp 3D paddle previews (transparent PNG) for the Locker UI."""
import bpy
import math
import os
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MODEL = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Models", "paddle.fbx")
TEX = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Textures")
OUT = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Sprites", "UI")

SPECS = [
    dict(front="#C82331", back_base=(0.025, 0.018, 0.020), handle="#8A5A2E", accent="#F2C56A", handle_tex="wood_handle.png"),
    dict(front="#1978B6", back_base=(0.020, 0.033, 0.042), handle="#0F3B54", accent="#75D8E8", handle_tex="wood_handle.png"),
    dict(front="#E7741B", back_base=(0.035, 0.020, 0.012), handle="#5E2E12", accent="#FFD66B", handle_tex="wood_handle.png"),
    dict(front="#D9A424", back_base=(0.020, 0.026, 0.021), handle="#2D2618", accent="#FFE08A", handle_tex="wood_handle.png"),
    dict(front="#6E42B6", back_base=(0.026, 0.018, 0.042), handle="#2A1B46", accent="#D8B7FF", handle_tex="wood_handle.png"),
    dict(front="#DDE9ED", back_base=(0.025, 0.045, 0.055), handle="#D7E0E4", accent="#7FD7E4", handle_tex="wood_handle.png"),
]


def hx(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


def make_mat(name, color=(0.8, 0.8, 0.8), rough=0.5, metal=0.0, tex=None, tint=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if tex:
        img = bpy.data.images.load(os.path.join(TEX, tex), check_existing=True)
        tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = img
        if tint is not None:
            mix = nt.nodes.new("ShaderNodeMixRGB"); mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 0.85
            mix.inputs[1].default_value = (*tint, 1)
            nt.links.new(tn.outputs[0], mix.inputs[2])
            nt.links.new(mix.outputs[0], bsdf.inputs["Base Color"])
        else:
            nt.links.new(tn.outputs[0], bsdf.inputs["Base Color"])
    return m


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=MODEL)
    objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    paddle = objs[0]
    bpy.context.view_layer.objects.active = paddle
    paddle.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    scene = bpy.context.scene
    # camera
    cam_data = bpy.data.cameras.new("Cam"); cam = bpy.data.objects.new("Cam", cam_data); scene.collection.objects.link(cam)
    scene.camera = cam
    cam_data.lens = 62
    cam.location = (0.235, -0.64, 0.16)
    target = Vector((0.0, 0.0, 0.088))
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    # lights
    def area(name, loc, energy, size, color=(1, 1, 1), target=(0, 0, 0.08)):
        ld = bpy.data.lights.new(name, 'AREA'); ld.energy = energy; ld.size = size; ld.color = color
        lo = bpy.data.objects.new(name, ld); scene.collection.objects.link(lo)
        lo.location = loc; lo.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    area("Key", (0.55, -0.75, 0.70), 9.5, 0.7, (1.0, 0.97, 0.92))
    area("Fill", (-0.65, -0.45, 0.25), 3.0, 0.85, (0.85, 0.93, 1.0))
    area("Rim", (0.25, 0.55, 0.65), 6.5, 0.6, (1.0, 0.95, 0.85))
    # world neutral bright
    w = bpy.data.worlds.new("W"); scene.world = w; w.use_nodes = True
    bg = w.node_tree.nodes.get("Background"); bg.inputs[0].default_value = (0.72, 0.76, 0.78, 1); bg.inputs[1].default_value = 0.28
    # ground shadow catcher? Transparent background desired, so no floor; add slight backdrop? Keep transparent.
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 40
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 512
    scene.render.resolution_y = 640
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.view_settings.view_transform = 'Standard'
    scene.view_settings.look = 'Medium High Contrast'
    scene.view_settings.exposure = -0.1

    # slot base materials
    for i, spec in enumerate(SPECS):
        mats = {
            "RubberFront": make_mat("PF", rough=0.50, tex=f"rubber_front_{i}.png"),
            "RubberBack": make_mat("PB", rough=0.52, tex=f"rubber_back_{i}.png"),
            "BladeWood": make_mat("PW", rough=0.55, tex="wood_blade.png"),
            "HandleWood": make_mat("PH", rough=0.42, tex=spec["handle_tex"], tint=None if spec["handle"] in ("#8A5A2E", "#D7E0E4") else None),
            "HandleAccent": make_mat("PA", rough=0.30, metal=0.45, color=hx(spec["accent"])),
            "HandleDark": make_mat("PD", rough=0.55, color=(0.03, 0.032, 0.035)),
        }
        # tint handle image via BSDF mix for dark/colored variants
        for slot in paddle.material_slots:
            base = slot.material.name.split(".")[0] if slot.material else ""
            for key, mat in mats.items():
                if base == key:
                    slot.material = mat
        # add tint to handle wood based on spec color for variant looks (Hue/Sat not needed; multiply)
        if spec["handle"] not in ("#8A5A2E",):
            hm = mats["HandleWood"]; nt = hm.node_tree
            bsdf = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]
            for l in list(bsdf.inputs["Base Color"].links): nt.links.remove(l)
            bsdf.inputs["Base Color"].default_value = (*hx(spec["handle"]), 1)
        scene.render.filepath = os.path.join(OUT, f"paddle_preview_{i}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDERED", scene.render.filepath)


if __name__ == "__main__":
    main()
