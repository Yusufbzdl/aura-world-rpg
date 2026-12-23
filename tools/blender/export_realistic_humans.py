"""
Blender 5.3.1 exporter for realistic human-proportioned characters:
  - Human_Soldier.fbx  (11.4k tris, 49 bones, Idle/Walk/Run baked actions, embedded PBR)
  - Human_RPM.fbx      (15.9k tris, 67 bones, 19 PBR textures, clean humanoid pose)
"""
import os
import bpy

ROOT = r"C:\AURAEGG PC"
LEGACY_CHARS = os.path.join(ROOT, "_legacy_godot", "assets", "characters")
OUT_CHARS = os.path.join(ROOT, "Assets", "_Project", "Art", "Characters")
os.makedirs(OUT_CHARS, exist_ok=True)


def export_human(src_name: str, dst_name: str, keep_actions: list):
    src = os.path.join(LEGACY_CHARS, src_name)
    dst = os.path.join(OUT_CHARS, dst_name)
    if not os.path.isfile(src):
        print(f"[SKIP] Missing {src}")
        return

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=src)

    # Remove unwanted actions (like TPose) so FBX stays lean & clean
    for act in list(bpy.data.actions):
        if keep_actions and act.name not in keep_actions:
            bpy.data.actions.remove(act)
    # Use fake user so kept actions definitely export
    for act in bpy.data.actions:
        act.use_fake_user = True

    try:
        bpy.ops.file.pack_all()
    except Exception:
        pass

    has_anim = len(bpy.data.actions) > 0
    bpy.ops.export_scene.fbx(
        filepath=dst,
        use_selection=False,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='-Z',
        axis_up='Y',
        bake_space_transform=False,
        object_types={'ARMATURE', 'MESH'},
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        bake_anim=has_anim,
        bake_anim_use_all_actions=has_anim,
        bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0.5,
        path_mode='COPY',
        embed_textures=True,
    )
    kb = os.path.getsize(dst) / 1024.0
    print(f"[OK] {src_name} -> {dst_name} ({kb:.1f} KB, actions={[a.name for a in bpy.data.actions]})")


def main():
    export_human("Soldier.glb", "Human_Soldier.fbx", ["Idle", "Walk", "Run"])
    export_human("RPM_Human.glb", "Human_RPM.fbx", [])


if __name__ == "__main__":
    main()
