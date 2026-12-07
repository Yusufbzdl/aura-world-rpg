class_name FloatingEgg3D
extends Node3D
## GDD V1.0 — Oyuncunun yanında süzülen 3B Aura Yumurtası (%50 çatlak, %90 nabız, %100 çatlamış).

var _shell: MeshInstance3D
var _crack_ring: MeshInstance3D
var _light: OmniLight3D
var _mat: StandardMaterial3D
var _time: float = 0.0


func _ready() -> void:
	_shell = MeshInstance3D.new()
	var sph := SphereMesh.new()
	sph.radius = 0.24
	sph.height = 0.48
	_shell.mesh = sph
	_shell.scale = Vector3(0.85, 1.18, 0.85)
	_mat = StandardMaterial3D.new()
	_mat.roughness = 0.25
	_mat.metallic = 0.2
	_shell.material_override = _mat
	add_child(_shell)

	_crack_ring = MeshInstance3D.new()
	var tor := TorusMesh.new()
	tor.inner_radius = 0.19
	tor.outer_radius = 0.23
	_crack_ring.mesh = tor
	_crack_ring.rotation_degrees = Vector3(25, 0, 15)
	var c_mat := StandardMaterial3D.new()
	c_mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	c_mat.albedo_color = Color(1, 1, 1)
	_crack_ring.material_override = c_mat
	_crack_ring.visible = false
	add_child(_crack_ring)

	_light = OmniLight3D.new()
	_light.omni_range = 3.0
	_light.light_energy = 0.9
	add_child(_light)

	GameState.egg_updated.connect(_refresh_egg)
	_refresh_egg()


func _refresh_egg() -> void:
	var egg := GameState.active_egg
	if egg == null or _mat == null:
		return
	var col := egg.get_element_color()
	_mat.albedo_color = col
	_mat.emission_enabled = true
	_mat.emission = col
	_mat.emission_energy_multiplier = 0.6 + (egg.incubation_progress / 100.0) * 1.4
	_light.light_color = col

	if _crack_ring:
		_crack_ring.visible = egg.incubation_progress >= 50.0
		(_crack_ring.material_override as StandardMaterial3D).albedo_color = col


func _process(delta: float) -> void:
	_time += delta
	position.y = 1.25 + sin(_time * 2.8) * 0.1
	if _shell:
		_shell.rotation.y += delta * 0.9
		var egg := GameState.active_egg
		if egg and egg.incubation_progress >= 90.0 and not egg.is_hatched:
			var pulse := 1.0 + sin(_time * 10.0) * 0.08
			_shell.scale = Vector3(0.85, 1.18, 0.85) * pulse
		else:
			_shell.scale = Vector3(0.85, 1.18, 0.85)
