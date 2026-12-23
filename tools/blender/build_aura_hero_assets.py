"""
Blender 5.3.1 procedural stylized-PBR asset generator for AURA WORLD (Unity 6 URP).
Eliminates ALL primitive BoxMesh/SphereMesh placeholders from _legacy_godot:
  - Aura_Egg_T1.fbx / Aura_Egg_T2.fbx / Aura_Egg_T3.fbx
  - Aura_SkySealShrine.fbx
  - Aura_DungeonPortal.fbx
  - Aura_CitadelGate.fbx
  - Creature_RuneGolem.fbx
  - Creature_CrystalElemental.fbx
  - Boss_AncientStoneGolem.fbx
  - Env_StylizedTree_A.fbx / Env_StylizedTree_B.fbx
  - Prop_MoonCrystal.fbx

Colors strictly follow docs/ART_BIBLE.md (AuraPalette).
Also renders EEVEE/Workbench preview contact sheets to tools/blender/previews/.
"""
import math
import os
import random
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

ROOT = r"C:\AURAEGG PC"
OUT_ART = os.path.join(ROOT, "Assets", "_Project", "Art")
PREVIEW_DIR = os.path.join(ROOT, "tools", "blender", "previews")
os.makedirs(PREVIEW_DIR, exist_ok=True)


def hex_rgba(h: str, a: float = 1.0):
    h = h.lstrip("#")
    # Convert sRGB hex -> linear approximation for Blender Principled BSDF
    vals = []
    for i in (0, 2, 4):
        c = int(h[i:i+2], 16) / 255.0
        lin = c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
        vals.append(lin)
    return (vals[0], vals[1], vals[2], a)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name: str, color_hex: str, roughness: float = 0.65, metallic: float = 0.0,
             emission_hex: str = None, emission_strength: float = 0.0):
    mat = bpy.data.materials.get(name)
    if mat:
        return mat
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = hex_rgba(color_hex)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if emission_hex and emission_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = hex_rgba(emission_hex)
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def assign_mat(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)


def add_bevel(obj, width=0.04, segments=2):
    mod = obj.modifiers.new(name="Bevel", type='BEVEL')
    mod.width = width
    mod.segments = segments
    mod.limit_method = 'ANGLE'
    mod.angle_limit = math.radians(30)
    return mod


def apply_mods_and_shade(obj, flat=False):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    for m in list(obj.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.ops.object.shade_flat() if flat else bpy.ops.object.shade_smooth()
    obj.select_set(False)


def create_tapered_box(name, size_x, size_y, size_z, top_scale=(0.85, 0.85), location=(0, 0, 0), rotation=(0, 0, 0), mat=None, bevel_w=0.04):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size_x
        v.co.y *= size_y
        v.co.z *= size_z
        if v.co.z > 0:
            v.co.x *= top_scale[0]
            v.co.y *= top_scale[1]
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = Euler([math.radians(a) for a in rotation], 'XYZ')
    bpy.context.collection.objects.link(obj)
    if mat:
        assign_mat(obj, mat)
    if bevel_w > 0:
        add_bevel(obj, bevel_w, 2)
    apply_mods_and_shade(obj, flat=True)
    return obj


def create_crystal_prism(name, radius=0.45, height=1.6, sides=6, location=(0, 0, 0), rotation=(0, 0, 0), mat=None):
    bm = bmesh.new()
    ring_bot = []
    ring_mid_low = []
    ring_mid_hi = []
    for i in range(sides):
        ang = (i / sides) * math.tau
        ca, sa = math.cos(ang), math.sin(ang)
        ring_bot.append(bm.verts.new((ca * radius * 0.55, sa * radius * 0.55, -height * 0.35)))
        ring_mid_low.append(bm.verts.new((ca * radius, sa * radius, -height * 0.12)))
        ring_mid_hi.append(bm.verts.new((ca * radius * 0.88, sa * radius * 0.88, height * 0.22)))
    tip_top = bm.verts.new((0, 0, height * 0.55))
    tip_bot = bm.verts.new((0, 0, -height * 0.5))

    for i in range(sides):
        ni = (i + 1) % sides
        bm.faces.new((tip_bot, ring_bot[ni], ring_bot[i]))
        bm.faces.new((ring_bot[i], ring_bot[ni], ring_mid_low[ni], ring_mid_low[i]))
        bm.faces.new((ring_mid_low[i], ring_mid_low[ni], ring_mid_hi[ni], ring_mid_hi[i]))
        bm.faces.new((ring_mid_hi[i], ring_mid_hi[ni], tip_top))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    obj.rotation_euler = Euler([math.radians(a) for a in rotation], 'XYZ')
    bpy.context.collection.objects.link(obj)
    if mat:
        assign_mat(obj, mat)
    apply_mods_and_shade(obj, flat=True)
    return obj


def join_and_export(name: str, out_path: str, preview_cam_dist: float = 5.0, preview_target_z: float = 1.0):
    objs = [o for o in bpy.data.objects if o.type == 'MESH']
    if not objs:
        print(f"[FAIL] No mesh for {name}")
        return
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    joined = bpy.context.view_layer.objects.active
    joined.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Smart UV unwrap if missing
    if not joined.data.uv_layers:
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
        bpy.ops.object.mode_set(mode='OBJECT')

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='-Z',
        axis_up='Y',
        bake_space_transform=True,
        object_types={'MESH'},
        mesh_smooth_type='FACE',
        path_mode='AUTO',
    )
    tri_count = sum(max(1, len(p.vertices) - 2) for p in joined.data.polygons)
    kb = os.path.getsize(out_path) / 1024.0
    print(f"[OK] {name} -> {os.path.basename(out_path)} ({tri_count} tris, {kb:.1f} KB)")

    # Quick EEVEE preview render (Blender 5.0+ uses 'BLENDER_EEVEE')
    try:
        render_preview(name, joined, preview_cam_dist, preview_target_z)
    except Exception as exc:
        print(f"[WARN] Preview render skipped for {name}: {exc}")


def render_preview(name: str, obj, cam_dist: float, target_z: float):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 640
    scene.render.resolution_y = 480
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = os.path.join(PREVIEW_DIR, f"{name}.png")

    world = bpy.data.worlds.new("PrevWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = hex_rgba("#131F35")
    bg.inputs["Strength"].default_value = 0.85
    scene.world = world

    # Key light
    key_data = bpy.data.lights.new("Key", type='SUN')
    key_data.energy = 3.2
    key_data.color = hex_rgba("#FFF2DC")[:3]
    key = bpy.data.objects.new("Key", key_data)
    key.rotation_euler = Euler((math.radians(52), math.radians(15), math.radians(35)))
    bpy.context.collection.objects.link(key)

    # Rim light
    rim_data = bpy.data.lights.new("Rim", type='AREA')
    rim_data.energy = 120.0
    rim_data.color = hex_rgba("#38D8FF")[:3]
    rim_data.size = 4.0
    rim = bpy.data.objects.new("Rim", rim_data)
    rim.location = (-cam_dist * 0.6, cam_dist * 0.8, target_z + cam_dist * 0.4)
    direction = Vector((0, 0, target_z)) - rim.location
    rim.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.collection.objects.link(rim)

    # Camera (3/4 front-right)
    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 42
    cam = bpy.data.objects.new("Cam", cam_data)
    cam.location = (cam_dist * 0.72, -cam_dist * 0.92, target_z + cam_dist * 0.36)
    cdir = Vector((0, 0, target_z)) - cam.location
    cam.rotation_euler = cdir.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.collection.objects.link(cam)
    scene.camera = cam

    bpy.ops.render.render(write_still=True)


# -------------------------------------------------------------------------
# 1. AURA EGGS (T1, T2, T3)
# -------------------------------------------------------------------------
def build_aura_egg(tier: int, shell_hex: str, accent_hex: str):
    clear_scene()
    m_shell = make_mat(f"EggShell_T{tier}", shell_hex, roughness=0.22, metallic=0.18)
    m_band = make_mat(f"EggBand_T{tier}", "#F6B73C", roughness=0.28, metallic=0.88)
    m_glow = make_mat(f"EggCore_T{tier}", accent_hex, roughness=0.12, metallic=0.1,
                      emission_hex=accent_hex, emission_strength=4.5)

    # Sculpted ovoid egg body
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=0.30)
    for v in bm.verts:
        # Taper top narrower than bottom for authentic egg silhouette
        z_norm = v.co.z / 0.30
        taper = 1.0 - 0.22 * max(0.0, z_norm) + 0.08 * min(0.0, z_norm)
        v.co.x *= taper * 0.95
        v.co.y *= taper * 0.95
        v.co.z = (v.co.z * 1.28) + 0.38
    mesh = bpy.data.meshes.new("EggShell")
    bm.to_mesh(mesh)
    bm.free()
    egg = bpy.data.objects.new("EggShell", mesh)
    bpy.context.collection.objects.link(egg)
    assign_mat(egg, m_shell)
    apply_mods_and_shade(egg, flat=False)

    # Ornamental rune bands (more ornate per tier)
    band_angles = [(18, 0, 0)] if tier == 1 else ([(18, 0, 12), (-16, 12, -10)] if tier == 2 else [(22, 0, 0), (-22, 25, 0), (0, 0, 90)])
    for i, rot in enumerate(band_angles):
        bpy.ops.mesh.primitive_torus_add(
            major_radius=0.31 + i * 0.015,
            minor_radius=0.022,
            major_segments=24,
            minor_segments=8,
            location=(0, 0, 0.38),
            rotation=[math.radians(a) for a in rot],
        )
        band = bpy.context.active_object
        band.name = f"EggBand_{i}"
        assign_mat(band, m_band)
        apply_mods_and_shade(band, flat=False)

    # Orbiting mini rune crystals around T2/T3
    crystal_count = tier + 1
    for i in range(crystal_count):
        ang = (i / crystal_count) * math.tau
        rad = 0.44
        create_crystal_prism(
            f"EggShard_{i}", radius=0.045, height=0.18 + tier * 0.02, sides=5,
            location=(math.cos(ang) * rad, math.sin(ang) * rad, 0.38 + math.sin(ang * 2) * 0.06),
            rotation=(12, -10, math.degrees(ang)),
            mat=m_glow,
        )

    join_and_export(
        f"Aura_Egg_T{tier}",
        os.path.join(OUT_ART, "Eggs", f"Aura_Egg_T{tier}.fbx"),
        preview_cam_dist=1.7,
        preview_target_z=0.38,
    )


# -------------------------------------------------------------------------
# 2. MOON CRYSTAL COLLECTIBLE
# -------------------------------------------------------------------------
def build_moon_crystal():
    clear_scene()
    m_stone = make_mat("CrystalBaseStone", "#4B5568", roughness=0.88)
    m_cry = make_mat("MoonCrystalMat", "#38D8FF", roughness=0.15, metallic=0.15, emission_hex="#38D8FF", emission_strength=3.8)
    m_gold = make_mat("CrystalGold", "#F6B73C", roughness=0.3, metallic=0.85)

    create_tapered_box("Base", 1.1, 1.1, 0.32, (0.78, 0.78), (0, 0, 0.16), mat=m_stone, bevel_w=0.05)
    create_crystal_prism("MainShard", 0.36, 1.65, 6, (0, 0, 1.05), (4, -3, 15), mat=m_cry)
    create_crystal_prism("SideShardA", 0.22, 0.95, 5, (0.28, 0.12, 0.62), (18, 22, 40), mat=m_cry)
    create_crystal_prism("SideShardB", 0.19, 0.78, 5, (-0.25, -0.18, 0.52), (-22, -18, -30), mat=m_cry)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.74, minor_radius=0.032, location=(0, 0, 1.02), rotation=(math.radians(24), math.radians(16), math.radians(15)))
    assign_mat(bpy.context.active_object, m_gold)
    apply_mods_and_shade(bpy.context.active_object, flat=False)

    join_and_export("Prop_MoonCrystal", os.path.join(OUT_ART, "Environment", "Props", "Prop_MoonCrystal.fbx"), 3.2, 0.95)


# -------------------------------------------------------------------------
# 3. SKY SEAL SHRINE (Chapter 5 Landmark)
# -------------------------------------------------------------------------
def build_sky_seal_shrine():
    clear_scene()
    m_stone = make_mat("ShrineStone", "#5C687C", roughness=0.82)
    m_dark = make_mat("ShrineDarkStone", "#2B3445", roughness=0.88)
    m_gold = make_mat("ShrineGold", "#F6B73C", roughness=0.28, metallic=0.85)
    m_cyan = make_mat("ShrineCyan", "#38D8FF", roughness=0.12, emission_hex="#38D8FF", emission_strength=4.8)

    # 2-tier octagonal dais
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=3.6, depth=0.35, location=(0, 0, 0.175))
    assign_mat(bpy.context.active_object, m_dark)
    add_bevel(bpy.context.active_object, 0.06, 2)
    apply_mods_and_shade(bpy.context.active_object, flat=True)

    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=2.6, depth=0.40, location=(0, 0, 0.55))
    assign_mat(bpy.context.active_object, m_stone)
    add_bevel(bpy.context.active_object, 0.06, 2)
    apply_mods_and_shade(bpy.context.active_object, flat=True)

    # 4 rune obelisks leaning slightly inward
    for i in range(4):
        ang = math.radians(45 + i * 90)
        x, y = math.cos(ang) * 2.55, math.sin(ang) * 2.55
        create_tapered_box(f"Obelisk_{i}", 0.58, 0.58, 3.6, (0.58, 0.58), (x, y, 2.3),
                           rotation=(0, 0, math.degrees(ang)), mat=m_dark, bevel_w=0.05)
        create_crystal_prism(f"ObeliskCap_{i}", 0.24, 0.72, 4, (x, y, 4.35), (0, 0, math.degrees(ang) + 45), mat=m_cyan)

    # Golden halo rings & central Sky Seal Crystal
    for r, rot in [(1.55, (72, 0, 0)), (1.18, (-65, 28, 12))]:
        bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=0.075, major_segments=32, minor_segments=10,
                                         location=(0, 0, 2.85), rotation=[math.radians(a) for a in rot])
        assign_mat(bpy.context.active_object, m_gold)
        apply_mods_and_shade(bpy.context.active_object, flat=False)

    create_crystal_prism("SkySealCore", 0.78, 2.65, 6, (0, 0, 2.85), (12, 0, 30), mat=m_cyan)

    join_and_export("Aura_SkySealShrine", os.path.join(OUT_ART, "Environment", "Landmarks", "Aura_SkySealShrine.fbx"), 9.5, 2.4)


# -------------------------------------------------------------------------
# 4. DUNGEON PORTAL
# -------------------------------------------------------------------------
def build_dungeon_portal():
    clear_scene()
    m_stone = make_mat("PortalStone", "#4B5568", roughness=0.84)
    m_dark = make_mat("PortalDark", "#262D3B", roughness=0.90)
    m_void = make_mat("PortalVoid", "#9D5CFF", roughness=0.10, emission_hex="#9D5CFF", emission_strength=4.5)
    m_gold = make_mat("PortalGold", "#F6B73C", roughness=0.30, metallic=0.85)

    # Base step
    create_tapered_box("BaseStep", 5.8, 2.2, 0.42, (0.92, 0.88), (0, 0, 0.21), mat=m_dark, bevel_w=0.06)

    # Arch segments forming a true pointed fantasy archway
    arch_segments = 11
    for i in range(arch_segments):
        t = i / (arch_segments - 1)
        ang = math.pi * t
        x = math.cos(ang) * 2.15
        z = 2.0 + math.sin(ang) * 2.65
        if i in (0, arch_segments - 1):
            create_tapered_box(f"Pillar_{i}", 0.95, 1.05, 2.3, (0.88, 0.88), (x, 0, 1.35), mat=m_stone, bevel_w=0.06)
        else:
            rot_y = math.degrees(ang - math.pi / 2)
            size_scale = 1.25 if i == arch_segments // 2 else 1.0
            create_tapered_box(f"Arch_{i}", 0.82 * size_scale, 0.95, 0.72 * size_scale, (0.9, 0.9),
                               (x, 0, z), rotation=(0, -rot_y, 0), mat=m_stone if i % 2 == 0 else m_dark, bevel_w=0.05)

    # Keystone crystal
    create_crystal_prism("Keystone", 0.34, 1.05, 4, (0, -0.42, 4.75), (0, 0, 45), mat=m_void)

    # Inner glowing portal vortex ring (raised above base step to eliminate clipping)
    bpy.ops.mesh.primitive_torus_add(major_radius=1.58, minor_radius=0.095, major_segments=32, minor_segments=10,
                                     location=(0, 0, 2.38), rotation=(math.radians(90), 0, 0))
    assign_mat(bpy.context.active_object, m_void)
    apply_mods_and_shade(bpy.context.active_object, flat=False)

    bpy.ops.mesh.primitive_torus_add(major_radius=1.78, minor_radius=0.055, major_segments=32, minor_segments=8,
                                     location=(0, 0, 2.38), rotation=(math.radians(90), 0, 0))
    assign_mat(bpy.context.active_object, m_gold)
    apply_mods_and_shade(bpy.context.active_object, flat=False)

    join_and_export("Aura_DungeonPortal", os.path.join(OUT_ART, "Environment", "Landmarks", "Aura_DungeonPortal.fbx"), 9.0, 2.4)


# -------------------------------------------------------------------------
# 5. AURA CITADEL GATE (Capital Landmark)
# -------------------------------------------------------------------------
def build_citadel_gate():
    clear_scene()
    m_stone = make_mat("CitadelStone", "#6A768C", roughness=0.80)
    m_dark = make_mat("CitadelDark", "#2E384B", roughness=0.88)
    m_roof = make_mat("CitadelRoof", "#2B4C8C", roughness=0.58)
    m_gold = make_mat("CitadelGold", "#F6B73C", roughness=0.28, metallic=0.85)
    m_cyan = make_mat("CitadelCrystal", "#38D8FF", roughness=0.14, emission_hex="#38D8FF", emission_strength=4.5)

    m_window = make_mat("CitadelWindow", "#F6B73C", roughness=0.2, emission_hex="#FFD27D", emission_strength=3.6)

    # Twin flanking towers
    for sx in (-5.8, 5.8):
        bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=2.55, depth=13.5, location=(sx, 0, 6.75))
        assign_mat(bpy.context.active_object, m_stone)
        add_bevel(bpy.context.active_object, 0.08, 2)
        apply_mods_and_shade(bpy.context.active_object, flat=True)

        # Warm glowing tower slit windows
        for wz in (5.0, 9.2):
            create_tapered_box(f"Win_{sx}_{wz}", 0.55, 0.35, 1.35, (0.72, 1.0), (sx, -2.42, wz), mat=m_window, bevel_w=0.02)

        # Stone collar & battlements
        bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=2.95, depth=1.1, location=(sx, 0, 13.5))
        assign_mat(bpy.context.active_object, m_dark)
        apply_mods_and_shade(bpy.context.active_object, flat=True)

        # Pointed royal-blue spire roof
        bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=3.25, radius2=0.15, depth=5.6, location=(sx, 0, 16.85))
        assign_mat(bpy.context.active_object, m_roof)
        apply_mods_and_shade(bpy.context.active_object, flat=True)

        # Gold finial ring + floating crystal
        bpy.ops.mesh.primitive_torus_add(major_radius=0.58, minor_radius=0.06, location=(sx, 0, 19.65))
        assign_mat(bpy.context.active_object, m_gold)
        apply_mods_and_shade(bpy.context.active_object, flat=False)
        create_crystal_prism(f"SpireOrb_{sx}", 0.42, 1.3, 6, (sx, 0, 20.35), mat=m_cyan)

    # Central bridge & pointed arch stones (walkable 6m wide clear opening)
    create_tapered_box("GateBridge", 10.6, 3.6, 3.2, (1.0, 1.0), (0, 0, 8.2), mat=m_stone, bevel_w=0.08)
    for i in range(9):
        t = i / 8.0
        ang = math.pi * t
        ax = math.cos(ang) * 3.15
        az = 4.65 + math.sin(ang) * 2.15
        rot_y = math.degrees(ang - math.pi / 2)
        create_tapered_box(f"GateArch_{i}", 1.15, 3.85, 0.82, (0.92, 0.96), (ax, 0, az),
                           rotation=(0, -rot_y, 0), mat=m_dark if i % 2 == 0 else m_stone, bevel_w=0.05)
    for bx in (-4.0, -2.0, 0.0, 2.0, 4.0):
        create_tapered_box(f"Merlon_{bx}", 1.1, 0.9, 1.15, (0.9, 0.9), (bx, -1.45, 10.35), mat=m_dark, bevel_w=0.04)

    # Tall central beacon spire
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=2.15, depth=12.0, location=(0, 1.8, 15.5))
    assign_mat(bpy.context.active_object, m_stone)
    apply_mods_and_shade(bpy.context.active_object, flat=True)
    create_tapered_box("CentralWin", 0.72, 0.35, 2.2, (0.7, 1.0), (0, -0.25, 16.5), mat=m_window, bevel_w=0.02)
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=2.75, radius2=0.08, depth=5.0, location=(0, 1.8, 24.0))
    assign_mat(bpy.context.active_object, m_roof)
    apply_mods_and_shade(bpy.context.active_object, flat=True)
    create_crystal_prism("CitadelBeacon", 0.95, 3.2, 6, (0, 1.8, 27.6), mat=m_cyan)

    # Golden gate crest & banners
    create_crystal_prism("GateCrest", 0.62, 1.85, 4, (0, -2.05, 8.2), (0, 0, 45), mat=m_gold)
    for sx in (-3.6, 3.6):
        create_tapered_box(f"Banner_{sx}", 0.95, 0.08, 2.4, (0.78, 1.0), (sx, -1.9, 7.6), mat=m_roof, bevel_w=0.01)

    join_and_export("Aura_CitadelGate", os.path.join(OUT_ART, "Environment", "Landmarks", "Aura_CitadelGate.fbx"), 34.0, 11.0)


# -------------------------------------------------------------------------
# 6. CREATURE: RUNE GOLEM (replaces BoxMesh wild enemy)
# -------------------------------------------------------------------------
def build_rune_golem():
    clear_scene()
    m_stone = make_mat("RG_Stone", "#3E4756", roughness=0.86)
    m_dark = make_mat("RG_Dark", "#252B36", roughness=0.90)
    m_rune = make_mat("RG_Rune", "#FF6A2B", roughness=0.18, emission_hex="#FF6A2B", emission_strength=4.5)

    # Tapered torso & pelvis
    create_tapered_box("Torso", 1.28, 0.85, 1.15, (1.18, 1.05), (0, 0, 1.55), mat=m_stone, bevel_w=0.06)
    create_tapered_box("Waist", 0.78, 0.62, 0.42, (1.1, 1.1), (0, 0, 0.88), mat=m_dark, bevel_w=0.04)
    # Glowing chest core
    create_crystal_prism("ChestCore", 0.24, 0.56, 4, (0, -0.46, 1.58), (90, 0, 45), mat=m_rune)

    # Crowned rune head
    create_tapered_box("Head", 0.62, 0.58, 0.56, (0.78, 0.84), (0, -0.08, 2.38), mat=m_dark, bevel_w=0.05)
    create_tapered_box("EyeBar", 0.44, 0.12, 0.10, (1.0, 1.0), (0, -0.34, 2.40), mat=m_rune, bevel_w=0.01)

    # Asymmetric shoulder pauldrons & chunky forearms
    for side in (-1, 1):
        create_tapered_box(f"Shoulder_{side}", 0.66, 0.68, 0.58, (0.72, 0.78),
                           (side * 0.88, 0, 1.98), rotation=(0, side * 14, 0), mat=m_stone, bevel_w=0.05)
        create_tapered_box(f"UpperArm_{side}", 0.36, 0.38, 0.68, (0.85, 0.85),
                           (side * 0.96, 0, 1.38), rotation=(8, side * 10, 0), mat=m_dark, bevel_w=0.04)
        create_tapered_box(f"ForeArm_{side}", 0.48, 0.50, 0.74, (0.75, 0.78),
                           (side * 1.02, -0.14, 0.78), rotation=(-18, side * 6, 0), mat=m_stone, bevel_w=0.05)
        create_tapered_box(f"Leg_{side}", 0.44, 0.52, 0.88, (0.82, 0.86),
                           (side * 0.38, 0, 0.44), mat=m_stone, bevel_w=0.04)

    join_and_export("Creature_RuneGolem", os.path.join(OUT_ART, "Creatures", "Creature_RuneGolem.fbx"), 4.6, 1.3)


# -------------------------------------------------------------------------
# 7. CREATURE: CRYSTAL ELEMENTAL
# -------------------------------------------------------------------------
def build_crystal_elemental():
    clear_scene()
    m_void = make_mat("CE_Core", "#9D5CFF", roughness=0.14, metallic=0.18, emission_hex="#9D5CFF", emission_strength=3.8)
    m_cyan = make_mat("CE_Accent", "#38D8FF", roughness=0.14, emission_hex="#38D8FF", emission_strength=3.2)
    m_dark = make_mat("CE_Shell", "#201B33", roughness=0.45, metallic=0.6)

    create_crystal_prism("CoreBody", 0.58, 1.9, 6, (0, 0, 1.45), (0, 0, 0), mat=m_void)
    create_crystal_prism("Crown", 0.34, 0.65, 5, (0, 0, 2.55), (0, 0, 36), mat=m_cyan)

    for i in range(4):
        ang = (i / 4) * math.tau + 0.4
        r = 0.88
        create_crystal_prism(f"Shard_{i}", 0.18, 0.78, 5,
                             (math.cos(ang) * r, math.sin(ang) * r, 1.35 + (i % 2) * 0.25),
                             (18, -14, math.degrees(ang)), mat=m_dark if i % 2 == 0 else m_cyan)

    bpy.ops.mesh.primitive_torus_add(major_radius=0.72, minor_radius=0.045, major_segments=24, minor_segments=8,
                                     location=(0, 0, 1.35), rotation=(math.radians(78), math.radians(15), 0))
    assign_mat(bpy.context.active_object, m_cyan)
    apply_mods_and_shade(bpy.context.active_object, flat=False)

    join_and_export("Creature_CrystalElemental", os.path.join(OUT_ART, "Creatures", "Creature_CrystalElemental.fbx"), 4.6, 1.45)


# -------------------------------------------------------------------------
# 8. BOSS: ANCIENT STONE GOLEM (~5m hero boss)
# -------------------------------------------------------------------------
def build_boss_ancient_stone_golem():
    clear_scene()
    m_stone = make_mat("BG_Stone", "#3F4944", roughness=0.88)
    m_moss = make_mat("BG_Moss", "#2F6840", roughness=0.92)
    m_dark = make_mat("BG_Dark", "#20262B", roughness=0.90)
    m_core = make_mat("BG_Core", "#38D8FF", roughness=0.12, emission_hex="#38D8FF", emission_strength=5.0)
    m_gold = make_mat("BG_Gold", "#F6B73C", roughness=0.30, metallic=0.85)

    # Massive tapered chest & armored back ridge
    create_tapered_box("Torso", 2.55, 1.72, 2.25, (1.22, 1.12), (0, 0, 3.05), mat=m_stone, bevel_w=0.10)
    create_tapered_box("BackRidge", 1.85, 0.95, 1.55, (0.72, 0.65), (0, 0.72, 3.75), rotation=(15, 0, 0), mat=m_moss, bevel_w=0.08)
    create_tapered_box("Pelvis", 1.55, 1.25, 0.85, (1.15, 1.05), (0, 0, 1.72), mat=m_dark, bevel_w=0.07)
    # Ancient golden rune belt
    create_tapered_box("Belt", 1.85, 1.42, 0.30, (1.02, 1.02), (0, 0, 1.98), mat=m_gold, bevel_w=0.04)

    # Glowing Rune Core + protective ring
    create_crystal_prism("BossCore", 0.56, 1.18, 6, (0, -0.92, 3.05), (90, 0, 30), mat=m_core)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.68, minor_radius=0.08, major_segments=20, minor_segments=8,
                                     location=(0, -0.88, 3.05), rotation=(math.radians(90), 0, 0))
    assign_mat(bpy.context.active_object, m_gold)
    apply_mods_and_shade(bpy.context.active_object, flat=False)

    # Head with rune horns
    create_tapered_box("Head", 1.15, 1.12, 1.05, (0.78, 0.82), (0, -0.18, 4.58), mat=m_moss, bevel_w=0.07)
    create_tapered_box("VisorGlow", 0.78, 0.18, 0.16, (1.0, 1.0), (0, -0.72, 4.62), mat=m_core, bevel_w=0.02)
    for side in (-1, 1):
        create_crystal_prism(f"Horn_{side}", 0.20, 0.95, 5,
                             (side * 0.62, -0.05, 5.15), rotation=(15, side * -28, 0), mat=m_dark)

    # Massive pauldrons, rune crystals on shoulders, articulated chunky arms, fists & pillar legs with knee guards
    for side in (-1, 1):
        create_tapered_box(f"Pauldron_{side}", 1.48, 1.48, 1.28, (0.62, 0.72),
                           (side * 1.88, 0, 3.88), rotation=(0, side * 18, 0), mat=m_moss, bevel_w=0.09)
        create_tapered_box(f"PauldronRim_{side}", 1.54, 1.54, 0.22, (0.95, 0.95),
                           (side * 1.82, 0, 3.32), rotation=(0, side * 18, 0), mat=m_gold, bevel_w=0.03)
        create_crystal_prism(f"ShoulderCry_{side}", 0.28, 1.15, 5,
                             (side * 2.15, 0.15, 4.78), rotation=(10, side * 26, 0), mat=m_core)
        create_crystal_prism(f"BackSpike_{side}", 0.22, 1.25, 5,
                             (side * 0.85, 0.95, 4.35), rotation=(-28, side * 16, 0), mat=m_core)
        create_tapered_box(f"UpperArm_{side}", 0.78, 0.82, 1.45, (0.86, 0.86),
                           (side * 2.02, -0.05, 2.65), rotation=(8, side * 10, 0), mat=m_dark, bevel_w=0.07)
        create_tapered_box(f"ForeArm_{side}", 1.12, 1.15, 1.65, (0.72, 0.75),
                           (side * 2.16, -0.35, 1.35), rotation=(-16, side * 5, 0), mat=m_stone, bevel_w=0.08)
        # Heavy stone knuckle guards
        create_tapered_box(f"Fist_{side}", 1.05, 0.75, 0.55, (0.85, 0.85),
                           (side * 2.18, -0.62, 0.52), rotation=(-12, 0, 0), mat=m_dark, bevel_w=0.05)
        create_tapered_box(f"Leg_{side}", 0.96, 1.15, 1.65, (0.80, 0.84),
                           (side * 0.75, 0, 0.82), mat=m_stone, bevel_w=0.07)
        create_tapered_box(f"KneeGuard_{side}", 0.72, 0.38, 0.52, (0.75, 1.0),
                           (side * 0.75, -0.62, 1.02), mat=m_moss, bevel_w=0.04)

    # Brow ridge & angular jaw for stronger heroic boss face
    create_tapered_box("BrowRidge", 1.25, 0.42, 0.24, (0.9, 1.0), (0, -0.65, 4.86), rotation=(8, 0, 0), mat=m_dark, bevel_w=0.03)
    create_tapered_box("JawPlate", 0.92, 0.38, 0.30, (0.8, 1.0), (0, -0.60, 4.18), mat=m_stone, bevel_w=0.03)

    join_and_export("Boss_AncientStoneGolem", os.path.join(OUT_ART, "Creatures", "Boss_AncientStoneGolem.fbx"), 10.5, 2.6)


# -------------------------------------------------------------------------
# 9. STYLIZED FANTASY TREES (replaces CylinderMesh + SphereMesh)
# -------------------------------------------------------------------------
def build_stylized_tree(variant: str, leaf_hex: str, seed_val: int):
    rng = random.Random(seed_val)
    clear_scene()
    m_bark = make_mat(f"TreeBark_{variant}", "#5A4232", roughness=0.90)
    m_leaf = make_mat(f"TreeLeaf_{variant}", leaf_hex, roughness=0.72)

    # Multi-segment curved tapered trunk
    bm = bmesh.new()
    segs = 7
    heights = [0.0, 0.7, 1.6, 2.7, 3.8, 4.6]
    radii = [0.68, 0.44, 0.34, 0.27, 0.20, 0.12]
    lean = [(0, 0), (0.04, 0.02), (0.14, -0.05), (0.06, -0.10), (-0.08, -0.02), (-0.05, 0.05)]
    rings = []
    for h, r, (lx, ly) in zip(heights, radii, lean):
        ring = []
        for i in range(segs):
            a = (i / segs) * math.tau
            flare = 1.18 if h == 0.0 and i % 2 == 0 else 1.0
            ring.append(bm.verts.new((lx + math.cos(a) * r * flare, ly + math.sin(a) * r * flare, h)))
        rings.append(ring)
    for k in range(len(rings) - 1):
        for i in range(segs):
            ni = (i + 1) % segs
            bm.faces.new((rings[k][i], rings[k][ni], rings[k + 1][ni], rings[k + 1][i]))
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    tmesh = bpy.data.meshes.new("Trunk")
    bm.to_mesh(tmesh)
    bm.free()
    trunk = bpy.data.objects.new("Trunk", tmesh)
    bpy.context.collection.objects.link(trunk)
    assign_mat(trunk, m_bark)
    apply_mods_and_shade(trunk, flat=True)

    # Faceted stylized icosphere foliage canopy clusters (no smooth balloons)
    clusters = [
        ((0.0, 0.0, 5.1), (2.25, 2.15, 1.55)),
        ((-1.25, 0.72, 4.35), (1.45, 1.4, 1.05)),
        ((1.22, -0.55, 4.45), (1.52, 1.38, 1.10)),
        ((0.35, 1.15, 4.25), (1.28, 1.25, 0.95)),
        ((-0.25, -0.95, 4.60), (1.35, 1.32, 1.00)),
        ((0.05, 0.05, 6.15), (1.35, 1.28, 1.02)),
    ]
    for i, (pos, sc) in enumerate(clusters):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=1.0, location=pos)
        cl = bpy.context.active_object
        cl.name = f"Canopy_{i}"
        cl.scale = sc
        cl.rotation_euler = Euler((rng.uniform(-0.2, 0.2), rng.uniform(-0.2, 0.2), rng.uniform(0, 6.28)))
        assign_mat(cl, m_leaf)
        apply_mods_and_shade(cl, flat=True)

    join_and_export(f"Env_StylizedTree_{variant}", os.path.join(OUT_ART, "Environment", "Foliage", f"Env_StylizedTree_{variant}.fbx"), 11.5, 3.6)


def main():
    build_aura_egg(1, "#38D8FF", "#9AF0FF")
    build_aura_egg(2, "#F6B73C", "#38D8FF")
    build_aura_egg(3, "#9D5CFF", "#F6B73C")
    build_moon_crystal()
    build_sky_seal_shrine()
    build_dungeon_portal()
    build_citadel_gate()
    build_rune_golem()
    build_crystal_elemental()
    build_boss_ancient_stone_golem()
    build_stylized_tree("A", "#2E7D4A", 101)
    build_stylized_tree("B", "#499A58", 202)
    print("=== ALL HERO ASSETS GENERATED SUCCESSFULLY ===")


if __name__ == "__main__":
    main()
