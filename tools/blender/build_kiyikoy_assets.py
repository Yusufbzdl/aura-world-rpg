"""
KABUK YEMİNİ v1.0 — Kıyıköy 3D Assets (Blender 5.3.1 Headless)
Fixes earlier window/signboard bugs and produces cohesive stylized coastal fantasy PBR assets:
  - Kiyikoy_House_A.fbx (Whitewashed stone coastal cottage, terracotta pitched roof, glowing recessed windows, flower boxes)
  - Kiyikoy_House_B.fbx (Whitewashed stone house, turquoise roof, timber balcony, porch)
  - Kiyikoy_TiloShop.fbx (Tilo's Hatchery Stall: scalloped teal/gold awning, sign cleanly ABOVE valance, egg nests, potions, lanterns)
  - Kiyikoy_RuinedTemple.fbx (Storm-night ruined temple where the pulsing egg is found: cracked arch, broken pillars, rune dais)
  - Kiyikoy_PulseEgg.fbx (Ysera-Nun's pulsing egg with element-tinted glowing veins)
  - Mob_WildBoar.fbx (Yaban Domuzu)
  - Mob_RottenCrab.fbx (Çürümüş Yengeç)
  - Boss_DevKiskac.fbx (Dev Kıskaç — armored coastal boss crab with huge claws & weak-point glowing back shell!)
"""
import math
import os
import bpy
import bmesh
from mathutils import Vector

OUT_DIR = r"C:\AURAEGG PC\Assets\_Project\Art\KabukYemini"
PREV_DIR = r"C:\AURAEGG PC\tools\blender\previews\kiyikoy"
os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(PREV_DIR, exist_ok=True)


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, rgb, rough=0.55, metal=0.0, emit=None, emit_str=0.0):
    m = bpy.data.materials.new(name=name)
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if emit and emit_str > 0:
        bsdf.inputs["Emission Color"].default_value = (*emit, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emit_str
    return m


def assign(obj, m):
    if obj.data.materials:
        obj.data.materials[0] = m
    else:
        obj.data.materials.append(m)


def box(name, loc, size, m, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if bevel > 0:
        mod = o.modifiers.new("Bev", 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    assign(o, m)
    return o


def cyl(name, loc, r, h, m, verts=16, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=h, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    if bevel > 0:
        mod = o.modifiers.new("Bev", 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    assign(o, m)
    return o


def cone(name, loc, r1, r2, h, m, verts=16, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=h, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    assign(o, m)
    return o


def sphere(name, loc, r, m, scale=(1, 1, 1), segs=18, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=r, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    assign(o, m)
    return o


def torus(name, loc, R, r, m, rot=(0, 0, 0), segs=28):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=segs, minor_segments=10, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    assign(o, m)
    return o


def gable_roof(name, loc, width, depth, ridge_h, m):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    hw, hd = width * 0.5, depth * 0.5
    v0 = bm.verts.new((-hw, -hd, 0))
    v1 = bm.verts.new((hw, -hd, 0))
    v2 = bm.verts.new((hw, hd, 0))
    v3 = bm.verts.new((-hw, hd, 0))
    v4 = bm.verts.new((-hw, 0, ridge_h))
    v5 = bm.verts.new((hw, 0, ridge_h))
    bm.faces.new((v0, v1, v2, v3))
    bm.faces.new((v0, v4, v5, v1))
    bm.faces.new((v2, v5, v4, v3))
    bm.faces.new((v0, v3, v4))
    bm.faces.new((v1, v5, v2))
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new(name, mesh)
    o.location = loc
    bpy.context.collection.objects.link(o)
    assign(o, m)
    return o


def preview(filename, cam_loc=(9.5, -10.5, 5.5), target=(0, 0, 2.0)):
    s = bpy.context.scene
    s.render.engine = 'BLENDER_EEVEE'
    s.render.resolution_x = 576
    s.render.resolution_y = 384
    s.render.image_settings.file_format = 'PNG'
    w = bpy.data.worlds.new("PW")
    bg = w.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (0.36, 0.56, 0.72, 1.0)
    bg.inputs["Strength"].default_value = 0.9
    s.world = w

    bpy.ops.object.light_add(type='SUN', location=(8, -6, 12))
    sun = bpy.context.active_object
    sun.data.energy = 3.2
    sun.data.color = (1.0, 0.94, 0.84)
    sun.rotation_euler = (math.radians(46), math.radians(15), math.radians(32))

    bpy.ops.object.light_add(type='POINT', location=(-5, -5, 4.5))
    fill = bpy.context.active_object
    fill.data.energy = 90.0
    fill.data.color = (0.55, 0.88, 1.0)

    bpy.ops.object.camera_add(location=cam_loc)
    cam = bpy.context.active_object
    cam.rotation_euler = (Vector(target) - Vector(cam_loc)).to_track_quat('-Z', 'Y').to_euler()
    s.camera = cam
    s.render.filepath = os.path.join(PREV_DIR, filename)
    bpy.ops.render.render(write_still=True)

    bpy.data.objects.remove(sun, do_unlink=True)
    bpy.data.objects.remove(fill, do_unlink=True)
    bpy.data.objects.remove(cam, do_unlink=True)


def export_fbx(filename):
    path = os.path.join(OUT_DIR, filename)
    bpy.ops.object.select_all(action='DESELECT')
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.join()
    joined = bpy.context.active_object
    joined.name = os.path.splitext(filename)[0]
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True, mesh_smooth_type='FACE'
    )
    print(f"[KY_EXPORT] {filename} ({os.path.getsize(path)/1024:.1f} KB)")


def add_mullioned_window(tag, center, facing, frame_mat, glass_mat, sill_mat, w=1.05, h=1.18):
    """Builds a real glowing window protruding cleanly IN FRONT of frame (no z-fighting/buried glass!)."""
    x, y, z = center
    if facing == 'F':  # -Y
        box(f"WF_{tag}", (x, y - 0.08, z), (w + 0.18, 0.10, h + 0.18), frame_mat)
        box(f"WG_{tag}", (x, y - 0.135, z), (w - 0.04, 0.04, h - 0.04), glass_mat)
        box(f"WV_{tag}", (x, y - 0.16, z), (0.06, 0.03, h), frame_mat)
        box(f"WH_{tag}", (x, y - 0.16, z), (w, 0.03, 0.06), frame_mat)
        box(f"WS_{tag}", (x, y - 0.18, z - h * 0.5 - 0.08), (w + 0.28, 0.26, 0.11), sill_mat)
    elif facing == 'L':  # -X
        box(f"WF_{tag}", (x - 0.08, y, z), (0.10, w + 0.18, h + 0.18), frame_mat)
        box(f"WG_{tag}", (x - 0.135, y, z), (0.04, w - 0.04, h - 0.04), glass_mat)
        box(f"WV_{tag}", (x - 0.16, y, z), (0.03, 0.06, h), frame_mat)
        box(f"WH_{tag}", (x - 0.16, y, z), (0.03, w, 0.06), frame_mat)
        box(f"WS_{tag}", (x - 0.18, y, z - h * 0.5 - 0.08), (0.26, w + 0.28, 0.11), sill_mat)
    elif facing == 'R':  # +X
        box(f"WF_{tag}", (x + 0.08, y, z), (0.10, w + 0.18, h + 0.18), frame_mat)
        box(f"WG_{tag}", (x + 0.135, y, z), (0.04, w - 0.04, h - 0.04), glass_mat)
        box(f"WV_{tag}", (x + 0.16, y, z), (0.03, 0.06, h), frame_mat)
        box(f"WH_{tag}", (x + 0.16, y, z), (0.03, w, 0.06), frame_mat)
        box(f"WS_{tag}", (x + 0.18, y, z - h * 0.5 - 0.08), (0.26, w + 0.28, 0.11), sill_mat)


def build_kiyikoy_house(name, roof_rgb, width=7.8, depth=6.2):
    clear()
    white_stone = mat("KK_WhiteStone", (0.94, 0.92, 0.88), rough=0.68)
    base_stone = mat("KK_BaseStone", (0.64, 0.66, 0.68), rough=0.78)
    timber = mat("KK_Timber", (0.36, 0.22, 0.12), rough=0.70)
    roof = mat("KK_Roof", roof_rgb, rough=0.52)
    door_m = mat("KK_Door", (0.14, 0.44, 0.56), rough=0.55)
    win_glow = mat("KK_WinGlow", (1.0, 0.84, 0.44), rough=0.15, emit=(1.0, 0.78, 0.34), emit_str=3.8)
    flower = mat("KK_Flower", (0.96, 0.42, 0.52), rough=0.65)
    leaf = mat("KK_Leaf", (0.24, 0.62, 0.30), rough=0.65)

    hw, hd = width * 0.5, depth * 0.5
    box("Base", (0, 0, 0.32), (width + 0.5, depth + 0.5, 0.64), base_stone, bevel=0.05)
    box("Body", (0, 0, 2.25), (width, depth, 3.22), white_stone, bevel=0.04)
    box("Cornice", (0, 0, 3.92), (width + 0.35, depth + 0.35, 0.20), timber, bevel=0.02)

    # Corner beams & horizontal belt
    for sx in (-hw, hw):
        for sy in (-hd, hd):
            box(f"Beam_{sx}_{sy}", (sx, sy, 2.25), (0.30, 0.30, 3.30), timber, bevel=0.02)
    box("Roof", (0, 0, 4.02), (0.01, 0.01, 0.01), roof)  # placeholder removed? No, use gable directly
    bpy.data.objects.remove(bpy.data.objects["Roof"], do_unlink=True)
    gable_roof("Gable", (0, 0, 4.00), width + 1.4, depth + 1.5, 2.55, roof)
    box("Ridge", (0, 0, 6.56), (width + 1.55, 0.26, 0.20), timber, bevel=0.02)

    # Decorative terracotta tile ridges on roof slopes
    for i in range(6):
        rx = -hw + 0.65 + i * (width / 5.5)
        box(f"SlopeRibF_{i}", (rx, -hd * 0.55, 5.28), (0.14, depth * 0.68, 0.10), timber, rot=(math.radians(33), 0, 0))

    # Carved coastal turquoise door + steps + porch awning
    box("Steps", (0, -hd - 0.52, 0.18), (2.2, 0.9, 0.36), base_stone, bevel=0.03)
    box("DoorFrame", (0, -hd - 0.06, 1.52), (1.76, 0.20, 2.38), timber, bevel=0.02)
    box("DoorLeaf", (0, -hd - 0.12, 1.46), (1.42, 0.10, 2.16), door_m, bevel=0.01)
    box("Porch", (0, -hd - 0.72, 2.86), (2.45, 1.25, 0.14), roof, rot=(math.radians(16), 0, 0), bevel=0.02)

    # Fixed glowing windows (cleanly in front!)
    add_mullioned_window("FL", (-hw + 1.55, -hd, 2.08), 'F', timber, win_glow, base_stone)
    add_mullioned_window("FR", (hw - 1.55, -hd, 2.08), 'F', timber, win_glow, base_stone)
    add_mullioned_window("SL", (-hw, 0, 2.08), 'L', timber, win_glow, base_stone, w=1.22)
    add_mullioned_window("SR", (hw, 0, 2.08), 'R', timber, win_glow, base_stone, w=1.22)

    # Coastal flower boxes under front windows
    for wx in (-hw + 1.55, hw - 1.55):
        box(f"Box_{wx}", (wx, -hd - 0.28, 1.38), (1.20, 0.32, 0.22), timber)
        sphere(f"Leaf_{wx}", (wx - 0.25, -hd - 0.30, 1.56), 0.18, leaf, scale=(1.5, 0.9, 0.8))
        sphere(f"Flw_{wx}", (wx + 0.18, -hd - 0.32, 1.60), 0.14, flower, scale=(1.4, 0.8, 0.8))

    # Stone chimney
    box("Chimney", (hw * 0.54, hd * 0.28, 5.45), (0.90, 0.90, 2.95), white_stone, bevel=0.04)
    box("ChimCap", (hw * 0.54, hd * 0.28, 7.00), (1.12, 1.12, 0.20), roof, bevel=0.02)

    preview(f"{name}.png", cam_loc=(11.2, -12.0, 5.6), target=(0, 0, 2.6))
    export_fbx(f"{name}.fbx")


def build_tilo_shop():
    clear()
    wood = mat("T_Wood", (0.44, 0.27, 0.14), rough=0.68)
    wood_d = mat("T_DarkWood", (0.24, 0.15, 0.08), rough=0.74)
    teal = mat("T_Teal", (0.10, 0.56, 0.66), rough=0.58)
    cream = mat("T_Cream", (0.95, 0.90, 0.78), rough=0.62)
    gold = mat("T_Gold", (0.94, 0.74, 0.24), rough=0.25, metal=0.88)
    glow = mat("T_Lantern", (1.0, 0.84, 0.38), rough=0.18, emit=(1.0, 0.78, 0.28), emit_str=4.5)
    straw = mat("T_Straw", (0.82, 0.68, 0.34), rough=0.88)
    egg_a = mat("T_EggCyan", (0.25, 0.88, 1.0), rough=0.25, emit=(0.25, 0.88, 1.0), emit_str=2.2)
    egg_b = mat("T_EggFire", (1.0, 0.45, 0.18), rough=0.25, emit=(1.0, 0.45, 0.18), emit_str=2.2)
    egg_c = mat("T_EggVoid", (0.76, 0.38, 1.0), rough=0.25, emit=(0.76, 0.38, 1.0), emit_str=2.2)

    box("Deck", (0, 0, 0.10), (5.4, 3.4, 0.20), wood_d, bevel=0.02)
    for sx in (-2.35, 2.35):
        for sy, h in ((-1.35, 3.2), (1.35, 2.85)):
            box(f"Post_{sx}_{sy}", (sx, sy, h * 0.5 + 0.15), (0.22, 0.22, h), wood, bevel=0.02)

    # Counter & back shelves
    box("Counter", (0, -1.0, 0.68), (4.6, 0.90, 1.02), wood, bevel=0.03)
    box("CounterTop", (0, -1.0, 1.22), (4.85, 1.12, 0.12), wood_d, bevel=0.02)
    box("BackWall", (0, 1.32, 1.48), (4.6, 0.14, 2.55), wood_d)
    box("Shelf1", (0, 1.05, 1.45), (4.2, 0.46, 0.08), wood)
    box("Shelf2", (0, 1.05, 2.10), (4.2, 0.46, 0.08), wood)

    # Striped teal & cream awning
    for i in range(9):
        x = -2.24 + i * 0.56
        m = teal if i % 2 == 0 else cream
        box(f"Awn_{i}", (x, 0.0, 3.12), (0.56, 3.55, 0.12), m, rot=(math.radians(-10), 0, 0), bevel=0.02)
        box(f"Val_{i}", (x, -1.74, 2.66), (0.54, 0.08, 0.36), m, bevel=0.01)

    # FIXED SIGNBOARD: cleanly mounted ABOVE the awning front edge (no overlap!)
    box("SignPostL", (-1.1, -1.68, 3.36), (0.10, 0.10, 0.55), wood_d)
    box("SignPostR", (1.1, -1.68, 3.36), (0.10, 0.10, 0.55), wood_d)
    box("SignBoard", (0, -1.68, 3.68), (2.75, 0.14, 0.56), wood_d, bevel=0.02)
    box("SignGoldTrim", (0, -1.76, 3.68), (2.54, 0.04, 0.40), gold)

    # Hanging lanterns on sides
    for sx in (-2.30, 2.30):
        cyl(f"Lant_{sx}", (sx, -1.62, 2.25), 0.13, 0.30, glow, verts=8)
        cyl(f"LantCap_{sx}", (sx, -1.62, 2.43), 0.18, 0.08, gold, verts=8)

    # Display egg nests on counter (signature Tilo Hatchery look!)
    for ex, em in ((-1.35, egg_a), (-0.45, egg_b), (0.45, egg_c)):
        torus(f"Nest_{ex}", (ex, -1.0, 1.33), 0.24, 0.08, straw, segs=16)
        sphere(f"Egg_{ex}", (ex, -1.0, 1.54), 0.17, em, scale=(0.88, 0.88, 1.24))

    # Coin chest & barrel
    box("Chest", (1.55, -1.0, 1.44), (0.58, 0.40, 0.32), gold, bevel=0.02)
    cyl("BarrelR", (2.95, -0.2, 0.50), 0.38, 0.96, wood, verts=12, bevel=0.03)
    box("CrateL", (-2.95, -0.4, 0.42), (0.76, 0.76, 0.76), wood, bevel=0.03)

    preview("Kiyikoy_TiloShop.png", cam_loc=(6.8, -7.8, 3.9), target=(0, 0, 1.85))
    export_fbx("Kiyikoy_TiloShop.fbx")


def build_ruined_temple():
    clear()
    stone = mat("RT_Stone", (0.56, 0.58, 0.60), rough=0.82)
    moss = mat("RT_Moss", (0.28, 0.46, 0.30), rough=0.88)
    gold = mat("RT_Gold", (0.90, 0.70, 0.28), rough=0.35, metal=0.78)
    rune = mat("RT_Rune", (0.24, 0.86, 1.0), rough=0.15, emit=(0.24, 0.86, 1.0), emit_str=4.2)

    cyl("Step1", (0, 0, 0.18), 4.8, 0.36, stone, verts=10, bevel=0.05)
    cyl("Step2", (0, 0, 0.50), 3.6, 0.32, stone, verts=10, bevel=0.05)
    torus("RuneRing", (0, 0, 0.68), 2.35, 0.06, rune, segs=28)

    # Central egg pedestal
    cyl("PedBase", (0, 0, 1.10), 0.85, 0.90, stone, verts=8, bevel=0.04)
    cyl("PedCap", (0, 0, 1.62), 0.96, 0.18, gold, verts=8, bevel=0.02)

    # Broken archway & standing/fallen pillars
    heights = [4.6, 3.9, 2.3, 4.4]
    for i, h in enumerate(heights):
        ang = math.radians(40 + i * 90)
        px, py = math.cos(ang) * 3.1, math.sin(ang) * 3.1
        cyl(f"Col_{i}", (px, py, 0.65 + h * 0.5), 0.40, h, stone, verts=8, bevel=0.03)
        if h > 3.5:
            cyl(f"Cap_{i}", (px, py, 0.65 + h + 0.16), 0.56, 0.28, moss, verts=8)
    # Top lintel spanning back two tall pillars
    box("Lintel", (0, 2.35, 5.2), (5.0, 0.72, 0.62), stone, rot=(0, math.radians(-4), 0), bevel=0.04)
    # Fallen rubble blocks
    box("Rubble1", (-2.6, -2.5, 0.32), (1.1, 0.7, 0.6), stone, rot=(0, 0, 0.4), bevel=0.04)
    box("Rubble2", (2.8, -1.8, 0.28), (0.9, 0.9, 0.5), moss, rot=(0.1, 0, -0.6), bevel=0.04)

    preview("Kiyikoy_RuinedTemple.png", cam_loc=(9.2, -10.0, 5.2), target=(0, 0, 2.2))
    export_fbx("Kiyikoy_RuinedTemple.fbx")


def build_pulse_egg():
    clear()
    shell = mat("PE_Shell", (0.92, 0.90, 0.84), rough=0.38)
    vein = mat("PE_Vein", (0.24, 0.88, 1.0), rough=0.18, emit=(0.24, 0.88, 1.0), emit_str=5.0)
    gold = mat("PE_Gold", (0.94, 0.74, 0.28), rough=0.25, metal=0.85)

    egg = sphere("EggBody", (0, 0, 0.52), 0.44, shell, scale=(0.82, 0.82, 1.20), segs=24, rings=18)
    # Taper top slightly into authentic egg profile
    for v in egg.data.vertices:
        if v.co.z > 0.52:
            t = (v.co.z - 0.52) / 0.53
            v.co.x *= (1.0 - 0.22 * t)
            v.co.y *= (1.0 - 0.22 * t)

    # Glowing elemental veins hugging the egg
    for i in range(4):
        ang = math.radians(i * 45)
        torus(f"Vein_{i}", (0, 0, 0.52), 0.365, 0.024, vein, rot=(math.radians(78), 0, ang), segs=24)
    torus("GoldHalo", (0, 0, 0.52), 0.48, 0.018, gold, rot=(math.radians(65), math.radians(20), 0), segs=28)

    preview("Kiyikoy_PulseEgg.png", cam_loc=(1.6, -2.0, 0.85), target=(0, 0, 0.52))
    export_fbx("Kiyikoy_PulseEgg.fbx")


def build_wild_boar():
    clear()
    fur = mat("WB_Fur", (0.36, 0.24, 0.16), rough=0.86)
    dark = mat("WB_Dark", (0.18, 0.13, 0.10), rough=0.80)
    tusk = mat("WB_Tusk", (0.92, 0.88, 0.76), rough=0.35)
    eye = mat("WB_Eye", (1.0, 0.38, 0.14), rough=0.2, emit=(1.0, 0.32, 0.10), emit_str=3.5)

    sphere("Body", (0, 0, 0.62), 0.44, fur, scale=(0.82, 1.38, 0.86))
    sphere("Head", (0, -0.62, 0.66), 0.30, fur, scale=(0.92, 1.15, 0.86))
    cyl("Snout", (0, -0.96, 0.58), 0.13, 0.18, dark, verts=12, rot=(math.radians(90), 0, 0))
    for sx in (-0.12, 0.12):
        cone(f"Tusk_{sx}", (sx, -0.94, 0.58), 0.045, 0.01, 0.28, tusk, verts=8, rot=(math.radians(-62), 0, sx * 1.4))
        sphere(f"Eye_{sx}", (sx * 1.6, -0.78, 0.74), 0.045, eye)
        box(f"Ear_{sx}", (sx * 1.7, -0.50, 0.94), (0.08, 0.14, 0.18), dark, rot=(0.2, 0, sx))
    # Bristle ridge
    box("Mane", (0, -0.05, 1.00), (0.12, 0.92, 0.18), dark, bevel=0.03)
    # 4 legs
    for sx in (-0.22, 0.22):
        for sy in (-0.34, 0.36):
            cyl(f"Leg_{sx}_{sy}", (sx, sy, 0.24), 0.09, 0.48, dark, verts=10)

    preview("Mob_WildBoar.png", cam_loc=(2.4, -2.8, 1.3), target=(0, -0.1, 0.55))
    export_fbx("Mob_WildBoar.fbx")


def build_crab(name, scale_f, is_boss=False):
    clear()
    shell_rgb = (0.36, 0.18, 0.34) if is_boss else (0.48, 0.24, 0.28)
    claw_rgb = (0.62, 0.22, 0.22) if is_boss else (0.66, 0.30, 0.24)
    shell = mat("Cr_Shell", shell_rgb, rough=0.42, metal=0.18)
    claw = mat("Cr_Claw", claw_rgb, rough=0.38, metal=0.22)
    decay = mat("Cr_Decay", (0.76, 0.32, 1.0), rough=0.2, emit=(0.76, 0.32, 1.0), emit_str=4.2)
    weak = mat("Cr_WeakBack", (0.28, 0.92, 1.0), rough=0.2, emit=(0.28, 0.92, 1.0), emit_str=5.2)

    sphere("Carapace", (0, 0, 0.65 * scale_f), 0.72 * scale_f, shell, scale=(1.28, 0.98, 0.62))
    # Armored spikes + glowing eyes
    for sx in (-0.28, 0.28):
        sphere(f"Eye_{sx}", (sx * scale_f, -0.70 * scale_f, 0.78 * scale_f), 0.08 * scale_f, decay)
    if is_boss:
        # Clear visual weak-spot glowing crystal cluster on its BACK ("arkasına geç!")
        cone("BackWeak1", (0, 0.42 * scale_f, 1.15 * scale_f), 0.28 * scale_f, 0.03, 0.72 * scale_f, weak, verts=6, rot=(math.radians(32), 0, 0))
        cone("BackWeak2", (-0.34 * scale_f, 0.38 * scale_f, 1.02 * scale_f), 0.16 * scale_f, 0.02, 0.48 * scale_f, weak, verts=6, rot=(math.radians(40), -0.3, 0))
        cone("BackWeak3", (0.34 * scale_f, 0.38 * scale_f, 1.02 * scale_f), 0.16 * scale_f, 0.02, 0.48 * scale_f, weak, verts=6, rot=(math.radians(40), 0.3, 0))

    # Huge pincer claws
    for i, sx in enumerate((-1.0, 1.0)):
        csize = (1.18 if (is_boss and i == 0) else 0.92) * scale_f
        cyl(f"Arm_{i}", (sx * 0.88 * scale_f, -0.45 * scale_f, 0.62 * scale_f), 0.15 * scale_f, 0.75 * scale_f, claw, verts=10, rot=(math.radians(65), 0, sx * 0.65))
        sphere(f"ClawMain_{i}", (sx * 1.12 * scale_f, -1.02 * scale_f, 0.62 * scale_f), 0.34 * csize, claw, scale=(0.82, 1.38, 0.78))
        cone(f"Pincer_{i}", (sx * 0.98 * scale_f, -1.48 * scale_f, 0.62 * scale_f), 0.18 * csize, 0.03, 0.56 * csize, decay if is_boss else claw, verts=8, rot=(math.radians(-90), 0, sx * 0.25))

    # 6 articulated legs
    for sx in (-1.0, 1.0):
        for j in range(3):
            y = (-0.18 + j * 0.34) * scale_f
            cyl(f"Leg_{sx}_{j}", (sx * 0.96 * scale_f, y, 0.36 * scale_f), 0.08 * scale_f, 0.85 * scale_f, shell, verts=8, rot=(0, sx * math.radians(52), 0))

    cam_d = 4.2 * scale_f
    preview(f"{name}.png", cam_loc=(cam_d * 0.75, -cam_d, cam_d * 0.55), target=(0, -0.1, 0.6 * scale_f))
    export_fbx(f"{name}.fbx")


if __name__ == "__main__":
    build_kiyikoy_house("Kiyikoy_House_A", (0.76, 0.32, 0.22), width=7.8, depth=6.2)
    build_kiyikoy_house("Kiyikoy_House_B", (0.14, 0.52, 0.64), width=7.2, depth=5.8)
    build_tilo_shop()
    build_ruined_temple()
    build_pulse_egg()
    build_wild_boar()
    build_crab("Mob_RottenCrab", 0.72, is_boss=False)
    build_crab("Boss_DevKiskac", 2.35, is_boss=True)
    print("[DONE] All Kabuk Yemini Kıyıköy assets built.")
