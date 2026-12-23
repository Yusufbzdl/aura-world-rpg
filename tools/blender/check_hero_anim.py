import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=r"C:\AURAEGG PC\Assets\_Project\Art\Characters\Hero_Knight.fbx")
print("FBX ACTIONS:", [(a.name, tuple(round(x,1) for x in a.frame_range)) for a in bpy.data.actions])
for o in bpy.data.objects:
    if o.type == 'ARMATURE':
        print("ARM:", o.name, "scale:", tuple(round(x,4) for x in o.scale), "bones:", len(o.data.bones))
        if o.animation_data:
            print("ACTIVE_ACT:", o.animation_data.action.name if o.animation_data.action else None)
            print("NLA:", [t.name for t in o.animation_data.nla_tracks])
# Check actual bone rotation diff between frame 1 and frame 10 of Walk
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
for act in bpy.data.actions:
    if 'Walk' in act.name or 'Idle' in act.name or 'Run' in act.name:
        arm.animation_data.action = act
        bpy.context.scene.frame_set(1)
        bpy.context.view_layer.update()
        b1 = arm.pose.bones.get('mixamorig:LeftUpLeg')
        q1 = tuple(round(x,3) for x in b1.rotation_quaternion) if b1 else None
        e1 = tuple(round(x,3) for x in b1.rotation_euler) if b1 else None
        bpy.context.scene.frame_set(12)
        bpy.context.view_layer.update()
        q2 = tuple(round(x,3) for x in b1.rotation_quaternion) if b1 else None
        e2 = tuple(round(x,3) for x in b1.rotation_euler) if b1 else None
        la = arm.pose.bones.get('mixamorig:LeftArm')
        la_q = tuple(round(x,3) for x in la.rotation_quaternion) if la else None
        print(f"TEST {act.name}: LUpLeg f1={q1}/{e1} f12={q2}/{e2} | LArm f12={la_q}")
