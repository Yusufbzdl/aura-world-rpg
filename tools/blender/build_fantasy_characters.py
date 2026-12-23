"""
KABUK YEMİNİ v1.0 — High-Fantasy Rigged Human Characters (Blender 5.3.1 Headless)
FIXED: Preserves QUATERNION rotation_mode on ALL bones so Soldier.glb's real human
       Idle / Walk / Run mocap animations play smoothly (ZERO T-pose!).
       Authors Attack / Cast / Parry / Dodge strictly using rotation_quaternion.
"""
import math
import os
import bpy
from mathutils import Vector, Euler, Matrix, Quaternion

SOLDIER_GLB = r"C:\AURAEGG PC\_legacy_godot\assets\characters\Soldier.glb"
KK_DIR = r"C:\AURAEGG PC\_legacy_godot\assets\models\kaykit\characters"
OUT_DIR = r"C:\AURAEGG PC\Assets\_Project\Art\Characters"
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, color, roughness=0.45, metallic=0.1, emission=None, emission_strength=0.0):
    m = bpy.data.materials.new(name=name)
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if emission is not None and emission_strength > 0:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    return m


def retint_soldier_body(body_tint, visor_color, visor_emit, metal=0.25, rough=0.48):
    for mat in bpy.data.materials:
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf is None:
            continue
        if "Visor" in mat.name:
            bsdf.inputs["Base Color"].default_value = (*visor_color, 1.0)
            bsdf.inputs["Emission Color"].default_value = (*visor_color, 1.0)
            bsdf.inputs["Emission Strength"].default_value = visor_emit
            bsdf.inputs["Roughness"].default_value = 0.2
            bsdf.inputs["Metallic"].default_value = 0.5
        elif "Body" in mat.name:
            nt = mat.node_tree
            bc_in = bsdf.inputs["Base Color"]
            if bc_in.is_linked:
                src_socket = bc_in.links[0].from_socket
                mix = nt.nodes.new("ShaderNodeMix")
                mix.data_type = 'RGBA'
                mix.blend_type = 'MULTIPLY'
                mix.inputs["Factor"].default_value = 0.78
                mix.inputs["B"].default_value = (*body_tint, 1.0)
                nt.links.new(src_socket, mix.inputs["A"])
                nt.links.new(mix.outputs["Result"], bc_in)
            else:
                bc_in.default_value = (*body_tint, 1.0)
            bsdf.inputs["Metallic"].default_value = metal
            bsdf.inputs["Roughness"].default_value = rough


def get_armature():
    for o in bpy.data.objects:
        if o.type == 'ARMATURE':
            return o
    return None


def attach_to_bone(obj, arm, bone_name, local_offset=(0, 0, 0), local_rot_deg=(0, 0, 0), world_scale=1.0):
    bpy.context.view_layer.update()
    bone = arm.data.bones.get(bone_name)
    if bone is None:
        return
    prev_pos = arm.data.pose_position
    arm.data.pose_position = 'REST'
    bpy.context.view_layer.update()

    b_world = arm.matrix_world @ bone.matrix_local
    b_pos = b_world.to_translation()
    obj.scale = (world_scale, world_scale, world_scale)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(scale=True)

    rot_mat = Euler([math.radians(a) for a in local_rot_deg], 'XYZ').to_matrix().to_4x4()
    obj.matrix_world = Matrix.Translation(b_pos + Vector(local_offset)) @ rot_mat
    bpy.context.view_layer.update()

    mw = obj.matrix_world.copy()
    obj.parent = arm
    obj.parent_type = 'BONE'
    obj.parent_bone = bone_name
    obj.matrix_world = mw

    arm.data.pose_position = prev_pos
    bpy.context.view_layer.update()


def import_kk_weapon(gltf_name):
    path = os.path.join(KK_DIR, gltf_name)
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new_objs = [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
    if not new_objs:
        return None
    if len(new_objs) > 1:
        bpy.ops.object.select_all(action='DESELECT')
        for o in new_objs:
            o.select_set(True)
        bpy.context.view_layer.objects.active = new_objs[0]
        bpy.ops.object.join()
        return bpy.context.active_object
    return new_objs[0]


def add_cape(arm, color):
    cape_mat = make_mat("Hero_Cape", color, roughness=0.72)
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    cape = bpy.context.active_object
    cape.name = "Hero_Cape"
    cape.scale = (0.44, 0.03, 0.90)
    bpy.ops.object.transform_apply(scale=True)
    for v in cape.data.vertices:
        if v.co.z < 0:
            v.co.x *= 1.35
            v.co.y -= 0.14
    cape.data.materials.append(cape_mat)
    attach_to_bone(cape, arm, "mixamorig:Spine2", local_offset=(0.0, -0.22, -0.44), local_rot_deg=(-8, 0, 0), world_scale=1.0)


def add_pauldrons(arm, color, metal=0.82):
    p_mat = make_mat("Hero_Pauldron", color, roughness=0.30, metallic=metal)
    for side, bn, off_x in (("L", "mixamorig:LeftArm", 0.06), ("R", "mixamorig:RightArm", -0.06)):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=10, radius=0.14)
        p = bpy.context.active_object
        p.name = f"Pauldron_{side}"
        p.scale = (1.15, 1.05, 0.72)
        bpy.ops.object.transform_apply(scale=True)
        p.data.materials.append(p_mat)
        attach_to_bone(p, arm, bn, local_offset=(off_x, 0.0, 0.04), world_scale=1.0)


def add_wizard_hat(arm, color, trim_color):
    hat_mat = make_mat("Hero_WizHat", color, roughness=0.65)
    trim_mat = make_mat("Hero_WizTrim", trim_color, roughness=0.32, metallic=0.85)
    bpy.ops.mesh.primitive_cone_add(vertices=18, radius1=0.22, radius2=0.02, depth=0.40)
    cone = bpy.context.active_object
    cone.name = "WizardHat_Cone"
    cone.data.materials.append(hat_mat)
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.28, depth=0.028)
    brim = bpy.context.active_object
    brim.name = "WizardHat_Brim"
    brim.location = (0, 0, -0.19)
    brim.data.materials.append(trim_mat)
    bpy.ops.object.select_all(action='DESELECT')
    cone.select_set(True)
    brim.select_set(True)
    bpy.context.view_layer.objects.active = cone
    bpy.ops.object.join()
    attach_to_bone(cone, arm, "mixamorig:Head", local_offset=(0.0, -0.02, 0.42), local_rot_deg=(-14, 0, 0), world_scale=1.0)


def add_crown_crest(arm, color):
    mat = make_mat("Hero_Crest", color, roughness=0.25, metallic=0.9)
    bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.04, radius2=0.015, depth=0.26)
    crest = bpy.context.active_object
    crest.name = "Helm_Crest"
    crest.scale = (0.65, 2.2, 1.0)
    bpy.ops.object.transform_apply(scale=True)
    crest.data.materials.append(mat)
    attach_to_bone(crest, arm, "mixamorig:Head", local_offset=(0.0, 0.0, 0.24), local_rot_deg=(12, 0, 0), world_scale=1.0)


def capture_idle_quats(arm):
    """Capture natural arms-down Idle pose quaternions from Soldier.glb frame 1 so Attack/Cast/Parry/Dodge start naturally."""
    idle = bpy.data.actions.get("Idle")
    snap = {}
    if idle:
        arm.animation_data.action = idle
        bpy.context.scene.frame_set(1)
        bpy.context.view_layer.update()
        for pb in arm.pose.bones:
            pb.rotation_mode = 'QUATERNION'
            snap[pb.name] = pb.rotation_quaternion.copy()
    return snap


def make_quat_action(arm, name, base_snap, deltas):
    """deltas: dict bone_name -> list of (frame, (dx, dy, dz)) degree offsets multiplied onto natural Idle quat!"""
    act = bpy.data.actions.new(name=name)
    act.use_fake_user = True
    arm.animation_data.action = act

    # First keyframe the natural base pose for all core bones at frame 1 so arms stay DOWN (never T-pose!)
    for bn, q0 in base_snap.items():
        pb = arm.pose.bones.get(bn)
        if pb is None:
            continue
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = q0.copy()
        if bn in deltas:
            continue
        pb.keyframe_insert(data_path="rotation_quaternion", frame=1)

    for bn, keys in deltas.items():
        pb = arm.pose.bones.get(bn)
        if pb is None:
            continue
        pb.rotation_mode = 'QUATERNION'
        q0 = base_snap.get(bn, Quaternion((1, 0, 0, 0)))
        for fr, degs in keys:
            dq = Euler([math.radians(a) for a in degs], 'XYZ').to_quaternion()
            pb.rotation_quaternion = q0 @ dq
            pb.keyframe_insert(data_path="rotation_quaternion", frame=fr)
    return act


def author_quaternion_actions(arm):
    # Remove TPose action so it never pollutes Unity
    tp = bpy.data.actions.get("TPose")
    if tp:
        bpy.data.actions.remove(tp)

    # Ensure ALL bones stay in QUATERNION mode (CRITICAL fix for Soldier.glb Idle/Walk/Run!)
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'

    for a in list(bpy.data.actions):
        a.use_fake_user = True

    base_snap = capture_idle_quats(arm)

    # Attack: right arm raise & diagonal slash starting from natural arms-down Idle pose
    make_quat_action(arm, "Attack", base_snap, {
        "mixamorig:Spine": [(1, (0, 0, 0)), (5, (-10, -20, 0)), (10, (16, 26, 0)), (16, (0, 0, 0))],
        "mixamorig:RightArm": [(1, (0, 0, 0)), (5, (-95, -20, -25)), (10, (35, 30, 18)), (16, (0, 0, 0))],
        "mixamorig:RightForeArm": [(1, (0, 0, 0)), (5, (-30, 0, 0)), (10, (-12, 0, 0)), (16, (0, 0, 0))],
    })

    # Cast: both hands raised forward
    make_quat_action(arm, "Cast", base_snap, {
        "mixamorig:Spine": [(1, (0, 0, 0)), (7, (-12, 0, 0)), (13, (10, 0, 0)), (20, (0, 0, 0))],
        "mixamorig:RightArm": [(1, (0, 0, 0)), (7, (-72, 0, -14)), (13, (-54, 0, -8)), (20, (0, 0, 0))],
        "mixamorig:LeftArm": [(1, (0, 0, 0)), (7, (-72, 0, 14)), (13, (-54, 0, 8)), (20, (0, 0, 0))],
    })

    # Parry: left arm shield brace
    make_quat_action(arm, "Parry", base_snap, {
        "mixamorig:Spine": [(1, (0, 0, 0)), (4, (8, -20, 0)), (10, (8, -20, 0)), (14, (0, 0, 0))],
        "mixamorig:LeftArm": [(1, (0, 0, 0)), (4, (-55, 28, 0)), (10, (-55, 28, 0)), (14, (0, 0, 0))],
        "mixamorig:LeftForeArm": [(1, (0, 0, 0)), (4, (-40, 0, 0)), (10, (-40, 0, 0)), (14, (0, 0, 0))],
    })

    # Dodge: forward dash crouch
    make_quat_action(arm, "Dodge", base_snap, {
        "mixamorig:Spine": [(1, (0, 0, 0)), (4, (32, 0, 0)), (8, (26, 0, 0)), (12, (0, 0, 0))],
        "mixamorig:LeftUpLeg": [(1, (0, 0, 0)), (4, (-30, 0, 0)), (12, (0, 0, 0))],
        "mixamorig:RightUpLeg": [(1, (0, 0, 0)), (4, (24, 0, 0)), (12, (0, 0, 0))],
    })

    # Set Idle back as active action before export!
    idle = bpy.data.actions.get("Idle")
    if idle:
        arm.animation_data.action = idle


def export_hero(filename):
    path = os.path.join(OUT_DIR, filename)
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.data.objects:
        if o.type in ('ARMATURE', 'MESH') and o.name != "Icosphere":
            o.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={'ARMATURE', 'MESH'},
        apply_unit_scale=True,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0.0,
        add_leaf_bones=False,
        mesh_smooth_type='FACE',
        path_mode='COPY',
        embed_textures=True,
    )
    print(f"[HERO_FIXED] {filename} ({os.path.getsize(path)/1024:.1f} KB) actions={[a.name for a in bpy.data.actions]}")


def build_hero(name, tint, visor, visor_emit, metal, rough, setup_fn):
    clear_scene()
    bpy.ops.import_scene.gltf(filepath=SOLDIER_GLB)
    ico = bpy.data.objects.get("Icosphere")
    if ico:
        bpy.data.objects.remove(ico, do_unlink=True)
    arm = get_armature()
    retint_soldier_body(tint, visor, visor_emit, metal=metal, rough=rough)
    setup_fn(arm)
    author_quaternion_actions(arm)
    export_hero(f"{name}.fbx")


def setup_knight(arm):
    add_pauldrons(arm, (0.76, 0.80, 0.88), metal=0.9)
    add_cape(arm, (0.14, 0.28, 0.66))
    add_crown_crest(arm, (0.94, 0.74, 0.28))
    sw = import_kk_weapon("sword_1handed.gltf")
    if sw:
        attach_to_bone(sw, arm, "mixamorig:RightHand", local_offset=(0.02, 0.02, 0.02), world_scale=0.46)
    sh = import_kk_weapon("shield_badge.gltf")
    if sh:
        attach_to_bone(sh, arm, "mixamorig:LeftForeArm", local_offset=(0.02, 0.14, -0.02), local_rot_deg=(0, 0, 180), world_scale=0.46)


def setup_mage(arm):
    add_pauldrons(arm, (0.34, 0.24, 0.68), metal=0.45)
    add_cape(arm, (0.28, 0.16, 0.56))
    add_wizard_hat(arm, (0.18, 0.24, 0.62), (0.94, 0.76, 0.30))
    st = import_kk_weapon("staff.gltf")
    if st:
        attach_to_bone(st, arm, "mixamorig:RightHand", local_offset=(0.0, 0.06, 0.06), world_scale=0.42)


def setup_archer(arm):
    add_pauldrons(arm, (0.30, 0.44, 0.26), metal=0.15)
    add_cape(arm, (0.16, 0.36, 0.22))
    qv = import_kk_weapon("quiver.gltf")
    if qv:
        attach_to_bone(qv, arm, "mixamorig:Spine2", local_offset=(0.12, -0.26, -0.06), local_rot_deg=(0, 0, 28), world_scale=0.42)
    cb = import_kk_weapon("crossbow_2handed.gltf")
    if cb:
        attach_to_bone(cb, arm, "mixamorig:RightHand", local_offset=(0.0, 0.18, 0.02), world_scale=0.40)


def setup_assassin(arm):
    add_cape(arm, (0.12, 0.10, 0.16))
    d1 = import_kk_weapon("dagger.gltf")
    if d1:
        attach_to_bone(d1, arm, "mixamorig:RightHand", local_offset=(0.0, 0.02, 0.02), world_scale=0.44)
    d2 = import_kk_weapon("dagger.gltf")
    if d2:
        attach_to_bone(d2, arm, "mixamorig:LeftHand", local_offset=(0.0, 0.02, 0.02), local_rot_deg=(0, 0, 180), world_scale=0.44)


def setup_blacksmith(arm):
    add_pauldrons(arm, (0.48, 0.34, 0.24), metal=0.65)
    ax = import_kk_weapon("axe_2handed.gltf")
    if ax:
        attach_to_bone(ax, arm, "mixamorig:RightHand", local_offset=(0.0, 0.02, 0.04), world_scale=0.42)


if __name__ == "__main__":
    build_hero("Hero_Knight", (0.76, 0.84, 1.00), (0.28, 0.88, 1.0), 3.6, 0.55, 0.35, setup_knight)
    build_hero("Hero_Mage", (0.58, 0.52, 0.96), (0.58, 0.36, 1.0), 4.5, 0.20, 0.55, setup_mage)
    build_hero("Hero_Archer", (0.56, 0.78, 0.54), (0.35, 0.95, 0.55), 3.0, 0.15, 0.62, setup_archer)
    build_hero("Hero_Assassin", (0.40, 0.36, 0.44), (0.98, 0.26, 0.32), 4.2, 0.35, 0.42, setup_assassin)
    build_hero("Hero_Blacksmith", (0.86, 0.62, 0.46), (1.0, 0.56, 0.18), 3.2, 0.40, 0.50, setup_blacksmith)
    print("[DONE] All 5 Quaternion-fixed heroes exported.")
