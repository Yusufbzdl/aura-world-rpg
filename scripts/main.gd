extends Node
## Ana giriş sahnesi: Giriş / Mod Seçimi ve Oyun Dünyası arasındaki geçişi yönetir.

const LOGIN_SCENE := preload("res://scenes/ui/login_mode_select.tscn")
const WORLD_SCENE := preload("res://scenes/world/aura_world_hub.tscn")

var current_scene: Node


func _ready() -> void:
	GameState.scene_switch_requested.connect(_switch_world_scene)
	_show_login()


func _switch_world_scene(scene_path: String) -> void:
	_clear_current()
	var packed := load(scene_path) as PackedScene
	if packed:
		var inst := packed.instantiate()
		add_child(inst)
		current_scene = inst


func _show_login() -> void:
	_clear_current()
	var login_ui := LOGIN_SCENE.instantiate()
	login_ui.enter_world_requested.connect(_enter_world)
	add_child(login_ui)
	current_scene = login_ui


func _enter_world() -> void:
	_clear_current()
	var world := WORLD_SCENE.instantiate()
	add_child(world)
	current_scene = world


func _clear_current() -> void:
	if current_scene:
		current_scene.queue_free()
		current_scene = null
