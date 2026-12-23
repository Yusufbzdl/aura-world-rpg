import bpy, math
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=r"C:\AURAEGG PC\Assets\_Project\Art\Characters\Hero_Knight.fbx")
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
walk = [a for a in bpy.data.actions if 'Walk' in a.name][0]
arm.animation_data.action = walk
bpy.context.scene.frame_set(12)
bpy.context.view_layer.update()
s = bpy.context.scene
s.render.engine = 'BLENDER_EEVEE'
s.render.resolution_x = 512; s.render.resolution_y = 512
s.world = bpy.data.worlds.new("W")
s.world.node_tree.nodes.get("Background").inputs["Color"].default_value = (0.16, 0.24, 0.36, 1.0)
bpy.ops.object.light_add(type='SUN', location=(4, 4, 6))
bpy.context.active_object.data.energy = 3.5
bpy.ops.object.camera_add(location=(2.2, 2.4, 1.4))
cam = bpy.context.active_object
cam.rotation_euler = (Vector((0, 0, 0.92)) - Vector((2.2, 2.4, 1.4))).to_track_quat('-Z', 'Y').to_euler()
s.camera = cam
s.render.filepath = r"C:\AURAEGG PC\tools\blender\previews\heroes\Hero_Knight_WalkFix.png"
bpy.ops.render.render(write_still=True)
