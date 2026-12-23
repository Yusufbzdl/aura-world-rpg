"""
Blender 5.3.1 headless batch converter:
Converts selected CC0 .glb / .gltf assets from _legacy_godot/assets into
Unity-ready .fbx files (axis_forward='-Z', axis_up='Y', embedded textures).
"""
import os
import sys
import bpy

ROOT = r"C:\AURAEGG PC"
LEGACY_MODELS = os.path.join(ROOT, "_legacy_godot", "assets", "models")
LEGACY_CHARS = os.path.join(ROOT, "_legacy_godot", "assets", "characters")
OUT_ART = os.path.join(ROOT, "Assets", "_Project", "Art")

JOBS = [
    # KayKit Stylized Characters (with rigs & animations)
    (os.path.join(LEGACY_MODELS, "kaykit", "characters", "Barbarian.glb"), os.path.join(OUT_ART, "Characters", "KK_Barbarian.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "characters", "Knight.glb"), os.path.join(OUT_ART, "Characters", "KK_Knight.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "characters", "Mage.glb"), os.path.join(OUT_ART, "Characters", "KK_Mage.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "characters", "Rogue.glb"), os.path.join(OUT_ART, "Characters", "KK_Rogue.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "characters", "Rogue_Hooded.glb"), os.path.join(OUT_ART, "Characters", "KK_RogueHooded.fbx")),

    # Flying Companion & Wildlife
    (os.path.join(LEGACY_CHARS, "Parrot.glb"), os.path.join(OUT_ART, "Characters", "Companion_Parrot.fbx")),
    (os.path.join(LEGACY_CHARS, "Stork.glb"), os.path.join(OUT_ART, "Characters", "Wildlife_Stork.fbx")),

    # KayKit Dungeon Modular Kit (for DungeonGolem & Citadel interiors)
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "wall.gltf.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_Wall.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "wall_arched.gltf.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_WallArched.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "wall_corner.gltf.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_WallCorner.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "wall_doorway.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_WallDoorway.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "pillar_decorated.gltf.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_Pillar.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "floor_tile_large.gltf.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_FloorLarge.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "floor_tile_large_rocks.gltf.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_FloorRocks.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "stairs_wide.gltf.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_StairsWide.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "torch_lit.gltf.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_TorchLit.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "chest_gold.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_ChestGold.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "barrel_large_decorated.gltf.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_Barrel.fbx")),
    (os.path.join(LEGACY_MODELS, "kaykit", "dungeon", "banner_shield_blue.gltf.glb"), os.path.join(OUT_ART, "Environment", "Dungeon", "Dungeon_BannerBlue.fbx")),

    # Selected CC0 Village / World Props
    (os.path.join(LEGACY_MODELS, "boulder_01", "boulder_01.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_Boulder.fbx")),
    (os.path.join(LEGACY_MODELS, "fern_02", "fern_02.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_Fern.fbx")),
    (os.path.join(LEGACY_MODELS, "tree_stump_01", "tree_stump_01.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_TreeStump.fbx")),
    (os.path.join(LEGACY_MODELS, "Barrel_01", "Barrel_01.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_Barrel.fbx")),
    (os.path.join(LEGACY_MODELS, "Lantern_01", "Lantern_01.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_Lantern.fbx")),
    (os.path.join(LEGACY_MODELS, "stone_fire_pit", "stone_fire_pit.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_FirePit.fbx")),
    (os.path.join(LEGACY_MODELS, "treasure_chest", "treasure_chest.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_TreasureChest.fbx")),
    (os.path.join(LEGACY_MODELS, "wooden_crate_01", "wooden_crate_01.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_Crate.fbx")),
    (os.path.join(LEGACY_MODELS, "WoodenTable_01", "WoodenTable_01.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_Table.fbx")),
    (os.path.join(LEGACY_MODELS, "WoodenChair_01", "WoodenChair_01.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_Chair.fbx")),
    (os.path.join(LEGACY_MODELS, "wooden_bookshelf_worn", "wooden_bookshelf_worn.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_Bookshelf.fbx")),
    (os.path.join(LEGACY_MODELS, "kite_shield", "kite_shield.gltf"), os.path.join(OUT_ART, "Environment", "Props", "Prop_KiteShield.fbx")),
]


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def convert_one(src_path: str, dst_path: str) -> bool:
    if not os.path.isfile(src_path):
        print(f"[SKIP] Missing source: {src_path}")
        return False

    os.makedirs(os.path.dirname(dst_path), exist_ok=True)
    clear_scene()

    try:
        bpy.ops.import_scene.gltf(filepath=src_path)
    except Exception as exc:
        print(f"[FAIL] Import {src_path}: {exc}")
        return False

    # Pack external textures so FBX embed works cleanly
    try:
        bpy.ops.file.pack_all()
    except Exception:
        pass

    has_armature = any(obj.type == 'ARMATURE' for obj in bpy.data.objects)

    # Unity 6000.7.1f1 standalone serializer crashes on multi-instance SkinnedMeshRenderer
    # exported from Blender 5.3.1 glTF->FBX (level0: Position out of bounds).
    # Export clean static meshes (visual pose preserved, zero SkinnedMeshRenderer crash).
    try:
        bpy.ops.export_scene.fbx(
            filepath=dst_path,
            use_selection=False,
            apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_UNITS',
            axis_forward='-Z',
            axis_up='Y',
            bake_space_transform=True,
            object_types={'MESH'},
            mesh_smooth_type='FACE',
            add_leaf_bones=False,
            bake_anim=False,
            path_mode='COPY',
            embed_textures=True,
        )
        size_kb = os.path.getsize(dst_path) / 1024.0
        print(f"[OK] {os.path.basename(src_path)} -> {os.path.basename(dst_path)} ({size_kb:.1f} KB, anim={has_armature})")
        return True
    except Exception as exc:
        print(f"[FAIL] Export {dst_path}: {exc}")
        return False


def main():
    ok_count = 0
    fail_count = 0
    for src, dst in JOBS:
        if convert_one(src, dst):
            ok_count += 1
        else:
            fail_count += 1
    print(f"=== SUMMARY: {ok_count} OK, {fail_count} FAILED / SKIPPED (total {len(JOBS)}) ===")
    if ok_count == 0:
        sys.exit(1)


if __name__ == "__main__":
    main()
