import bpy, os
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=r"C:\AURAEGG PC\_legacy_godot\assets\characters\Soldier.glb")
for obj in bpy.data.objects:
    print(f"OBJ: {obj.name} type={obj.type} dims={tuple(round(x,3) for x in obj.dimensions)}")
    if obj.type == 'ARMATURE':
        print("BONES:", [b.name for b in obj.data.bones])
print("ACTIONS:", [a.name for a in bpy.data.actions])
for m in bpy.data.materials:
    print("MAT:", m.name)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=r"C:\AURAEGG PC\_legacy_godot\assets\characters\RPM_Human.glb")
print("=== RPM ===")
for obj in bpy.data.objects:
    if obj.type in ('ARMATURE', 'MESH'):
        print(f"RPM_OBJ: {obj.name} type={obj.type} dims={tuple(round(x,3) for x in obj.dimensions)}")
