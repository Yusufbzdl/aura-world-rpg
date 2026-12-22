class_name QuestGuideArrow
extends Node3D
## Pasha Fencer Tarzı 3D Görev Takip Oku: Aktif görevin hedefine doğru yönelir.

var _arrow_mesh: MeshInstance3D


func _ready() -> void:
	_arrow_mesh = MeshInstance3D.new()
	var prism := PrismMesh.new()
	prism.size = Vector3(0.32, 0.45, 0.14)
	_arrow_mesh.mesh = prism
	_arrow_mesh.rotation_degrees.x = -90.0

	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.albedo_color = Color(1.0, 0.82, 0.18)
	_arrow_mesh.material_override = mat
	add_child(_arrow_mesh)


func _process(_delta: float) -> void:
	var p := get_parent() as Node3D
	if p == null or (p.get_parent() and p.get_parent().name == "DungeonGolem"):
		visible = false
		return

	var q := GameState.get_current_active_quest()
	if q == null:
		visible = false
		return

	visible = true
	var target := Vector3.ZERO
	match q.chapter:
		1: target = Vector3(-12.5, 0, -16.5) # Demirci Usta
		2: target = Vector3(22.0, 0, -38.0)  # Fısıltı Mağarası Portalı
		3: target = Vector3(14.0, 0, -16.0)  # Simyacı Elara
		4: target = Vector3(0.0, 0, 0.0)     # Merkez Sunak
		5: target = Vector3(0.0, 0, -43.5)   # Gökyüzü Mührü Kristali
		6: target = Vector3(0.0, 0, -95.0)   # Kuzey Elit Bölgesi

	var flat_target := Vector3(target.x, global_position.y, target.z)
	if global_position.distance_to(flat_target) > 1.5:
		look_at(flat_target, Vector3.UP)
