"""
AURA WORLD Capital Architectural Landmarks & Medieval Houses (Blender 5.3.1 Headless)
Generates high-detail stylized high-fantasy FBX assets + EEVEE previews:
  - Aura_SummonAltar.fbx (Grand stepped octagonal summoning altar, 4 rune pillars, astrolabe rings, crystal, braziers)
  - Aura_MarketStall_Blue.fbx & Aura_MarketStall_Red.fbx (Grand Bazaar merchant stalls with awnings, lanterns, goods)
  - Aura_BlacksmithForge.fbx (Stone forge hearth, glowing coals, anvil on oak stump, weapon rack, quench barrel)
  - Aura_AlchemyStand.fbx (Apothecary counter with glowing potions, mortar, shelves)
  - Aura_TownFountain.fbx (Tiered stone fountain with glowing cyan aura water)
  - Aura_MedievalHouse_A.fbx & Aura_MedievalHouse_B.fbx (Real pitched gable roofs, timber beams, recessed glowing windows)
"""
import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix

OUT_DIR = r"C:\AURAEGG PC\Assets\_Project\Art\Environment\Landmarks"
PREV_DIR = r"C:\AURAEGG PC\tools\blender\previews\landmarks"
os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(PREV_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, base_color, roughness=0.55, metallic=0.0, emission=None, emission_strength=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if emission is not None and emission_strength > 0:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def assign_mat(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)


def add_box(name, loc, scale, mat, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    assign_mat(obj, mat)
    return obj


def add_cyl(name, loc, radius, depth, mat, verts=16, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    assign_mat(obj, mat)
    return obj


def add_cone(name, loc, r1, r2, depth, mat, verts=16, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    assign_mat(obj, mat)
    return obj


def add_torus(name, loc, major_r, minor_r, mat, rot=(0, 0, 0), segs=36):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_r, minor_radius=minor_r,
        major_segments=segs, minor_segments=10,
        location=loc, rotation=rot
    )
    obj = bpy.context.active_object
    obj.name = name
    assign_mat(obj, mat)
    return obj


def add_uv_sphere(name, loc, radius, mat, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=18, ring_count=12, radius=radius, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    assign_mat(obj, mat)
    return obj


def add_prism_roof(name, loc, width, depth, ridge_h, mat):
    """True pitched triangular gable roof prism centered on loc (bottom at loc.z)."""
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
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    bpy.context.collection.objects.link(obj)
    assign_mat(obj, mat)
    return obj


def render_preview(filename, cam_loc=(9.5, -10.5, 6.5), target=(0, 0, 2.2)):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 640
    scene.render.resolution_y = 400
    scene.render.image_settings.file_format = 'PNG'
    scene.world = bpy.data.worlds.new("PrevWorld")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (0.12, 0.17, 0.28, 1.0)
    bg.inputs["Strength"].default_value = 0.9

    bpy.ops.object.light_add(type='SUN', location=(8, -6, 12))
    sun = bpy.context.active_object
    sun.data.energy = 3.2
    sun.rotation_euler = (math.radians(48), math.radians(15), math.radians(35))

    bpy.ops.object.light_add(type='POINT', location=(-5, -5, 5))
    fill = bpy.context.active_object
    fill.data.energy = 120.0
    fill.data.color = (0.55, 0.85, 1.0)

    bpy.ops.object.camera_add(location=cam_loc)
    cam = bpy.context.active_object
    direction = Vector(target) - Vector(cam_loc)
    cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam

    scene.render.filepath = os.path.join(PREV_DIR, filename)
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
        filepath=path,
        use_selection=True,
        object_types={'MESH'},
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,
        mesh_smooth_type='FACE',
    )
    size_kb = os.path.getsize(path) / 1024.0
    print(f"[EXPORT] {filename} ({size_kb:.1f} KB)")


def build_summon_altar():
    clear_scene()
    marble = make_mat("Altar_Marble", (0.86, 0.85, 0.82), roughness=0.32)
    slate = make_mat("Altar_Slate", (0.20, 0.24, 0.34), roughness=0.50)
    gold = make_mat("Altar_Gold", (0.94, 0.72, 0.26), roughness=0.25, metallic=0.88)
    cyan = make_mat("Altar_CyanRune", (0.22, 0.86, 1.0), roughness=0.15, emission=(0.22, 0.86, 1.0), emission_strength=4.5)
    fire = make_mat("Altar_Fire", (1.0, 0.45, 0.12), roughness=0.2, emission=(1.0, 0.45, 0.12), emission_strength=5.0)
    iron = make_mat("Altar_Iron", (0.16, 0.17, 0.20), roughness=0.45, metallic=0.8)

    # Stepped octagonal dais
    add_cyl("Step1", (0, 0, 0.18), 4.6, 0.36, slate, verts=8, bevel=0.04)
    add_cyl("Step2", (0, 0, 0.50), 3.7, 0.32, marble, verts=8, bevel=0.04)
    add_cyl("Step3", (0, 0, 0.80), 2.8, 0.28, slate, verts=8, bevel=0.04)
    add_torus("RuneOuter", (0, 0, 0.96), 2.45, 0.06, cyan, segs=32)
    add_torus("RuneInner", (0, 0, 0.96), 1.45, 0.05, gold, segs=24)

    # Central pedestal + floating prism crystal + astrolabe rings
    add_cyl("PedestalBase", (0, 0, 1.32), 0.78, 0.82, marble, verts=8, bevel=0.04)
    add_cyl("PedestalCap", (0, 0, 1.80), 0.92, 0.18, gold, verts=8, bevel=0.02)
    add_cone("CrystalTop", (0, 0, 3.65), 0.52, 0.02, 1.15, cyan, verts=6)
    add_cone("CrystalBot", (0, 0, 2.75), 0.02, 0.52, 0.85, cyan, verts=6)
    add_torus("AstroRing1", (0, 0, 3.20), 1.25, 0.055, gold, rot=(math.radians(62), math.radians(18), 0), segs=36)
    add_torus("AstroRing2", (0, 0, 3.20), 1.52, 0.04, gold, rot=(math.radians(-48), math.radians(32), 0), segs=36)

    # 4 corner rune pillars with golden caps & rune strips
    for i in range(4):
        ang = math.radians(45 + i * 90)
        px, py = math.cos(ang) * 3.0, math.sin(ang) * 3.0
        add_cyl(f"PillarBase_{i}", (px, py, 0.95), 0.52, 0.65, slate, verts=8, bevel=0.03)
        add_cyl(f"Pillar_{i}", (px, py, 2.95), 0.34, 3.45, marble, verts=8, bevel=0.03)
        add_cyl(f"PillarCap_{i}", (px, py, 4.78), 0.50, 0.32, gold, verts=8, bevel=0.03)
        add_box(f"PillarRune_{i}", (math.cos(ang) * 2.68, math.sin(ang) * 2.68, 2.9), (0.08, 0.12, 2.2), cyan, rot=(0, 0, ang))
        add_cone(f"PillarFinial_{i}", (px, py, 5.25), 0.22, 0.02, 0.65, cyan, verts=6)

        # Brazier between pillars
        bang = math.radians(i * 90)
        bx, by = math.cos(bang) * 3.9, math.sin(bang) * 3.9
        add_cyl(f"BrazierStem_{i}", (bx, by, 0.85), 0.14, 0.95, iron, verts=8)
        add_cone(f"BrazierBowl_{i}", (bx, by, 1.42), 0.22, 0.42, 0.32, iron, verts=8)
        add_uv_sphere(f"BrazierFire_{i}", (bx, by, 1.66), 0.24, fire, scale=(1, 1, 1.35))

    render_preview("Aura_SummonAltar.png", cam_loc=(9.5, -10.5, 5.8), target=(0, 0, 2.6))
    export_fbx("Aura_SummonAltar.fbx")


def build_market_stall(name, fabric_rgb, accent_rgb):
    clear_scene()
    wood = make_mat("Stall_Wood", (0.42, 0.26, 0.14), roughness=0.72)
    wood_dark = make_mat("Stall_DarkWood", (0.24, 0.15, 0.09), roughness=0.78)
    fabric = make_mat("Stall_Fabric", fabric_rgb, roughness=0.68)
    accent = make_mat("Stall_Accent", accent_rgb, roughness=0.65)
    gold = make_mat("Stall_Gold", (0.94, 0.72, 0.24), roughness=0.28, metallic=0.85)
    glow = make_mat("Stall_Lantern", (1.0, 0.82, 0.38), roughness=0.2, emission=(1.0, 0.76, 0.28), emission_strength=4.0)
    crate = make_mat("Stall_Crate", (0.58, 0.40, 0.22), roughness=0.78)
    potion_b = make_mat("Stall_PotionB", (0.2, 0.78, 1.0), roughness=0.15, emission=(0.2, 0.78, 1.0), emission_strength=2.5)
    potion_r = make_mat("Stall_PotionR", (0.95, 0.25, 0.35), roughness=0.15, emission=(0.95, 0.25, 0.35), emission_strength=2.5)

    # Platform base
    add_box("Base", (0, 0, 0.08), (4.8, 3.0, 0.16), wood_dark, bevel=0.02)

    # 4 timber posts
    for sx in (-2.1, 2.1):
        for sy, h in ((-1.2, 3.1), (1.2, 2.75)):
            add_box(f"Post_{sx}_{sy}", (sx, sy, h * 0.5 + 0.1), (0.20, 0.20, h), wood, bevel=0.02)

    # Counter + back display shelf
    add_box("CounterFront", (0, -0.92, 0.62), (4.2, 0.82, 0.96), wood, bevel=0.03)
    add_box("CounterTop", (0, -0.92, 1.12), (4.45, 1.04, 0.10), wood_dark, bevel=0.02)
    add_box("BackPanel", (0, 1.18, 1.4), (4.2, 0.14, 2.4), wood_dark)
    add_box("Shelf", (0, 0.96, 1.55), (3.8, 0.44, 0.08), wood)

    # Striped sloped fabric awning
    for i in range(7):
        x = -1.98 + i * 0.66
        m = fabric if i % 2 == 0 else accent
        add_box(f"Awning_{i}", (x, 0.0, 2.98), (0.66, 3.25, 0.12), m, rot=(math.radians(-11), 0, 0), bevel=0.02)
        add_box(f"Valance_{i}", (x, -1.58, 2.52), (0.64, 0.08, 0.42), m, bevel=0.01)

    # Crossbeam sign
    add_box("SignBoard", (0, -1.50, 2.90), (2.2, 0.12, 0.46), wood_dark, bevel=0.02)
    add_box("SignTrim", (0, -1.57, 2.90), (2.05, 0.04, 0.34), gold)

    # Lanterns on front corners
    for sx in (-2.05, 2.05):
        add_cyl(f"Lantern_{sx}", (sx, -1.48, 2.15), 0.12, 0.28, glow, verts=8)
        add_cyl(f"LanternCap_{sx}", (sx, -1.48, 2.32), 0.17, 0.08, gold, verts=8)

    # Goods on counter & crates beside stall
    add_cyl("Potion1", (-1.1, -0.9, 1.32), 0.11, 0.30, potion_b, verts=12)
    add_cyl("Potion2", (-0.82, -0.95, 1.28), 0.09, 0.24, potion_r, verts=12)
    add_box("ClothBolt", (0.7, -0.92, 1.28), (0.72, 0.38, 0.24), accent, bevel=0.04)
    add_box("ChestSmall", (1.55, -0.92, 1.30), (0.58, 0.42, 0.30), gold, bevel=0.02)
    add_box("SideCrate1", (-2.65, -0.4, 0.42), (0.72, 0.72, 0.72), crate, bevel=0.03)
    add_cyl("SideBarrel", (2.65, 0.2, 0.48), 0.36, 0.88, wood, verts=12, bevel=0.03)

    render_preview(f"{name}.png", cam_loc=(6.2, -6.8, 3.6), target=(0, 0, 1.5))
    export_fbx(f"{name}.fbx")


def build_blacksmith_forge():
    clear_scene()
    stone = make_mat("Forge_Stone", (0.34, 0.35, 0.39), roughness=0.78)
    stone_dark = make_mat("Forge_DarkStone", (0.18, 0.19, 0.22), roughness=0.82)
    iron = make_mat("Forge_Iron", (0.18, 0.20, 0.24), roughness=0.38, metallic=0.88)
    wood = make_mat("Forge_Wood", (0.40, 0.25, 0.13), roughness=0.76)
    ember = make_mat("Forge_Embers", (1.0, 0.38, 0.08), roughness=0.25, emission=(1.0, 0.36, 0.06), emission_strength=6.0)
    water = make_mat("Forge_Water", (0.18, 0.65, 0.85), roughness=0.12)

    # Hearth & chimney hood
    add_box("HearthBase", (-1.1, 0.2, 0.65), (2.2, 1.7, 1.3), stone, bevel=0.04)
    add_box("Coals", (-1.1, 0.12, 1.32), (1.4, 1.0, 0.18), ember)
    add_box("HoodBack", (-1.1, 0.85, 2.5), (2.2, 0.45, 2.6), stone_dark, bevel=0.03)
    add_cone("Hood", (-1.1, 0.32, 2.75), 1.45, 0.52, 1.25, stone_dark, verts=4, rot=(0, 0, math.radians(45)))
    add_box("Chimney", (-1.1, 0.45, 4.15), (0.85, 0.85, 1.8), stone, bevel=0.03)

    # Anvil on oak stump
    add_cyl("Stump", (1.25, -0.35, 0.42), 0.44, 0.84, wood, verts=12, bevel=0.03)
    add_box("AnvilBase", (1.25, -0.35, 0.92), (0.52, 0.34, 0.18), iron, bevel=0.02)
    add_box("AnvilWaist", (1.25, -0.35, 1.08), (0.36, 0.22, 0.22), iron, bevel=0.01)
    add_box("AnvilTop", (1.25, -0.35, 1.26), (0.82, 0.34, 0.18), iron, bevel=0.02)
    add_cone("AnvilHorn", (1.82, -0.35, 1.26), 0.12, 0.02, 0.42, iron, verts=10, rot=(0, math.radians(90), 0))

    # Quench barrel
    add_cyl("Barrel", (0.55, 0.72, 0.48), 0.42, 0.96, wood, verts=12, bevel=0.02)
    add_cyl("BarrelWater", (0.55, 0.72, 0.94), 0.37, 0.05, water, verts=12)

    render_preview("Aura_BlacksmithForge.png", cam_loc=(6.0, -6.5, 3.8), target=(0, 0.2, 1.6))
    export_fbx("Aura_BlacksmithForge.fbx")


def build_town_fountain():
    clear_scene()
    marble = make_mat("Fnt_Marble", (0.82, 0.84, 0.88), roughness=0.35)
    trim = make_mat("Fnt_Trim", (0.58, 0.62, 0.70), roughness=0.45)
    gold = make_mat("Fnt_Gold", (0.94, 0.74, 0.28), roughness=0.25, metallic=0.88)
    water = make_mat("Fnt_Water", (0.20, 0.80, 0.98), roughness=0.08, emission=(0.14, 0.68, 0.96), emission_strength=1.8)

    add_cyl("OuterBase", (0, 0, 0.16), 3.4, 0.32, trim, verts=12, bevel=0.04)
    add_torus("BasinRim", (0, 0, 0.62), 2.85, 0.26, marble, segs=24)
    add_cyl("WaterLow", (0, 0, 0.56), 2.72, 0.18, water, verts=24)
    add_cyl("Col1", (0, 0, 1.25), 0.56, 1.35, marble, verts=12, bevel=0.03)
    add_cone("Bowl2", (0, 0, 1.98), 0.65, 1.48, 0.42, marble, verts=16)
    add_cyl("WaterMid", (0, 0, 2.16), 1.32, 0.08, water, verts=16)
    add_cyl("Col2", (0, 0, 2.65), 0.28, 0.92, gold, verts=10)
    add_uv_sphere("TopOrb", (0, 0, 3.35), 0.32, water)

    render_preview("Aura_TownFountain.png", cam_loc=(7.2, -7.2, 4.2), target=(0, 0, 1.5))
    export_fbx("Aura_TownFountain.fbx")


def build_medieval_house(name, roof_rgb, wall_rgb, width=8.0, depth=6.6):
    clear_scene()
    stone = make_mat("H_Stone", (0.44, 0.44, 0.48), roughness=0.78)
    wall = make_mat("H_Wall", wall_rgb, roughness=0.72)
    wood = make_mat("H_Wood", (0.34, 0.21, 0.12), roughness=0.74)
    roof = make_mat("H_Roof", roof_rgb, roughness=0.62)
    win = make_mat("H_WinGlow", (1.0, 0.80, 0.36), roughness=0.18, emission=(1.0, 0.72, 0.26), emission_strength=3.6)
    door_mat = make_mat("H_Door", (0.28, 0.16, 0.09), roughness=0.68)

    hw, hd = width * 0.5, depth * 0.5
    # Stone foundation plinth
    add_box("Foundation", (0, 0, 0.35), (width + 0.5, depth + 0.5, 0.70), stone, bevel=0.05)
    # Main stucco body
    add_box("Body", (0, 0, 2.35), (width, depth, 3.40), wall, bevel=0.03)
    # Subtle timber overhang upper band
    add_box("UpperTrim", (0, 0, 4.02), (width + 0.3, depth + 0.3, 0.24), wood, bevel=0.02)

    # Half-timber framing beams on all sides
    for sx in (-hw, 0.0, hw):
        for sy in (-hd - 0.06, hd + 0.06):
            add_box(f"Post_{sx}_{sy}", (sx, sy, 2.35), (0.26, 0.16, 3.45), wood)
    for sy in (-hd, 0.0, hd):
        for sx in (-hw - 0.06, hw + 0.06):
            add_box(f"SidePost_{sx}_{sy}", (sx, sy, 2.35), (0.16, 0.26, 3.45), wood)
    add_box("MidBeamF", (0, -hd - 0.06, 2.45), (width + 0.2, 0.14, 0.20), wood)
    add_box("MidBeamB", (0, hd + 0.06, 2.45), (width + 0.2, 0.14, 0.20), wood)

    # Pitched triangular gable roof with generous overhang + ridge beam
    add_prism_roof("GableRoof", (0, 0, 4.08), width + 1.35, depth + 1.45, 2.75, roof)
    add_box("RidgeBeam", (0, 0, 6.86), (width + 1.5, 0.26, 0.22), wood, bevel=0.02)

    # Carved arched/framed door + steps
    add_box("DoorStep", (0, -hd - 0.55, 0.20), (2.2, 0.9, 0.40), stone, bevel=0.04)
    add_box("DoorFrame", (0, -hd - 0.10, 1.52), (1.72, 0.24, 2.38), wood, bevel=0.02)
    add_box("DoorLeaf", (0, -hd - 0.04, 1.46), (1.42, 0.14, 2.18), door_mat)
    # Small porch awning over doorway
    add_box("PorchAwning", (0, -hd - 0.65, 2.86), (2.4, 1.15, 0.16), roof, rot=(math.radians(18), 0, 0), bevel=0.02)

    # Glowing mullioned windows (front left/right + sides)
    for wx in (-hw + 1.45, hw - 1.45):
        add_box(f"WinFrameF_{wx}", (wx, -hd - 0.08, 2.10), (1.15, 0.16, 1.25), wood)
        add_box(f"WinGlassF_{wx}", (wx, -hd - 0.11, 2.10), (0.90, 0.08, 0.98), win)
        add_box(f"WinSillF_{wx}", (wx, -hd - 0.22, 1.46), (1.28, 0.28, 0.14), stone)
    for sx in (-hw - 0.08, hw + 0.08):
        add_box(f"WinFrameS_{sx}", (sx, 0, 2.10), (0.16, 1.35, 1.25), wood)
        add_box(f"WinGlassS_{sx}", (sx, 0, 2.10), (0.08, 1.08, 0.98), win)

    # Stone chimney rising through roof
    add_box("Chimney", (hw * 0.56, hd * 0.34, 5.65), (0.92, 0.92, 3.1), stone, bevel=0.04)
    add_box("ChimneyCap", (hw * 0.56, hd * 0.34, 7.26), (1.12, 1.12, 0.22), stone, bevel=0.03)

    render_preview(f"{name}.png", cam_loc=(11.5, -12.5, 6.2), target=(0, 0, 2.8))
    export_fbx(f"{name}.fbx")


if __name__ == "__main__":
    build_summon_altar()
    build_market_stall("Aura_MarketStall_Blue", (0.14, 0.34, 0.68), (0.92, 0.88, 0.78))
    build_market_stall("Aura_MarketStall_Red", (0.68, 0.16, 0.20), (0.94, 0.86, 0.72))
    build_blacksmith_forge()
    build_town_fountain()
    build_medieval_house("Aura_MedievalHouse_A", (0.58, 0.24, 0.18), (0.90, 0.85, 0.75), width=8.2, depth=6.6)
    build_medieval_house("Aura_MedievalHouse_B", (0.18, 0.32, 0.54), (0.86, 0.86, 0.82), width=7.6, depth=6.2)
    print("[DONE] All capital landmarks & medieval houses built.")
