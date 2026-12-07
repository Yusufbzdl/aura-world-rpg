class_name DungeonPortal
extends Node3D
## Açık dünya bölgelerindeki fiziksel 3D Zindan Giriş Portalı (Fısıltı Mağarası / Golem Arenası).

var portal_name: String = "Fısıltı Mağarası"
var target_scene: String = "res://scenes/world/dungeon_golem.tscn"
var _ring: MeshInstance3D
var _triggered: bool = false


func setup(p_name: String, p_scene: String = "res://scenes/world/dungeon_golem.tscn") -> void:
	add_to_group("dungeon_portals")
	portal_name = p_name
	target_scene = p_scene

	# Taş kemer sütunları
	var mat_stone := StandardMaterial3D.new()
	mat_stone.albedo_color = Color(0.28, 0.30, 0.36)
	mat_stone.roughness = 0.85

	for sx in [-1.8, 1.8]:
		var pillar := MeshInstance3D.new()
		var box := BoxMesh.new()
		box.size = Vector3(0.9, 4.2, 0.9)
		pillar.mesh = box
		pillar.material_override = mat_stone
		pillar.position = Vector3(sx, 2.1, 0)
		add_child(pillar)

	var lintel := MeshInstance3D.new()
	var lbox := BoxMesh.new()
	lbox.size = Vector3(4.6, 0.8, 1.0)
	lintel.mesh = lbox
	lintel.material_override = mat_stone
	lintel.position = Vector3(0, 4.4, 0)
	add_child(lintel)

	# Dönen parlayan portal halkası
	_ring = MeshInstance3D.new()
	var torus := TorusMesh.new()
	torus.inner_radius = 1.15
	torus.outer_radius = 1.45
	_ring.mesh = torus
	_ring.position = Vector3(0, 2.1, 0)
	_ring.rotation_degrees.x = 90.0

	var mat_portal := StandardMaterial3D.new()
	mat_portal.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat_portal.albedo_color = Color(0.45, 0.25, 1.0)
	_ring.material_override = mat_portal
	add_child(_ring)

	var light := OmniLight3D.new()
	light.position = Vector3(0, 2.2, 0)
	light.light_color = Color(0.55, 0.35, 1.0)
	light.omni_range = 10.0
	light.light_energy = 2.4
	add_child(light)

	var lbl := Label3D.new()
	lbl.text = "%s\n[Girmek İçin Yürüyün]" % portal_name
	lbl.position = Vector3(0, 5.4, 0)
	lbl.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	lbl.font_size = 40
	lbl.outline_size = 6
	lbl.modulate = Color(0.75, 0.55, 1.0)
	add_child(lbl)

	var area := Area3D.new()
	var col := CollisionShape3D.new()
	var sph := SphereShape3D.new()
	sph.radius = 2.0
	col.shape = sph
	area.position = Vector3(0, 1.6, 0)
	area.add_child(col)
	area.body_entered.connect(_on_body_entered)
	add_child(area)


func _process(delta: float) -> void:
	if _ring:
		_ring.rotation.z += delta * 1.8


func _on_body_entered(body: Node3D) -> void:
	if _triggered or not (body is PlayerController):
		return
	_triggered = true
	NetworkManager.send_chat_message("Sistem", "%s zindanına giriliyor..." % portal_name)
	GameState.scene_switch_requested.emit(target_scene)
