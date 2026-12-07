class_name BossGolem
extends CharacterBody3D
## Ancient Stone Golem — Faz değiştiren dev 3D zindan bossu.

signal hp_changed(current_hp: int, max_hp: int, phase: int)
signal boss_defeated

@export var max_hp: int = 5000
var current_hp: int = 5000
var current_phase: int = 1
var _time: float = 0.0
var _attack_timer: float = 2.8
var _is_dead: bool = false

@onready var visual_root: Node3D = $VisualRoot
@onready var core_mesh: MeshInstance3D = $VisualRoot/RuneCore
@onready var col_shape: CollisionShape3D = $CollisionShape3D


func _ready() -> void:
	add_to_group("boss_golem")
	current_hp = max_hp
	hp_changed.emit(current_hp, max_hp, current_phase)


func _process(delta: float) -> void:
	if _is_dead:
		return
	_time += delta * (2.2 if current_phase == 2 else 1.1)
	if visual_root:
		visual_root.position.y = sin(_time * 2.0) * 0.08
		visual_root.rotation.z = sin(_time) * 0.025

	_attack_timer -= delta
	if _attack_timer <= 0.0:
		_attack_timer = 2.4 if current_phase == 2 else 3.6
		_trigger_slam_attack()


func _trigger_slam_attack() -> void:
	var player := get_tree().get_first_node_in_group("player") as PlayerController
	if player == null:
		return
	var target_pos := Vector3(player.global_position.x, 0.08, player.global_position.z)

	# Kırmızı uyarı halkası (1.0 sn sonra darbe iner)
	var warn := MeshInstance3D.new()
	var cyl := CylinderMesh.new()
	cyl.top_radius = 4.2
	cyl.bottom_radius = 4.2
	cyl.height = 0.06
	warn.mesh = cyl
	warn.position = target_pos
	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.albedo_color = Color(1.0, 0.15, 0.15, 0.45)
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	warn.material_override = mat
	get_parent().add_child(warn)

	var tw := warn.create_tween()
	tw.tween_property(mat, "albedo_color:a", 0.85, 0.95)
	tw.tween_callback(func():
		if not _is_dead and is_instance_valid(player):
			var flat_dist := Vector2(player.global_position.x - target_pos.x, player.global_position.z - target_pos.z).length()
			if flat_dist <= 4.2:
				player.take_damage(130.0 if current_phase == 2 else 90.0, self)
			SkillVFX.spawn_shockwave_ring(get_parent(), target_pos + Vector3(0, 0.08, 0), 4.2, Color(1.0, 0.32, 0.12))
			SkillVFX.spawn_skill_particles(get_parent(), target_pos + Vector3(0, 0.5, 0), "flame_shield", 30)
		warn.queue_free()
	)


func take_damage(amount: int, is_combo: bool = false) -> void:
	if _is_dead or current_hp <= 0:
		return

	current_hp = max(0, current_hp - amount)
	_flash_hit()
	if get_parent():
		SkillVFX.spawn_damage_number(get_parent(), global_position + Vector3(0, 3.4, 0), amount, is_combo)

	if current_phase == 1 and current_hp <= max_hp * 0.5:
		current_phase = 2
		_set_rage_visuals()
		NetworkManager.send_chat_message("Parti/Zindan", "Ancient Stone Golem Faz 2'ye geçti! (Öfke Modu)")

	hp_changed.emit(current_hp, max_hp, current_phase)

	if is_combo:
		NetworkManager.send_chat_message("Parti/Zindan", "ELEMENTAL COMBO! Golem'e %d hasar!" % amount)

	if current_hp == 0:
		_is_dead = true
		col_shape.disabled = true
		boss_defeated.emit()
		GameState.add_spare_egg("Kadim Golem Yumurtası", AuraEggData.AuraElement.HOLY_GOLD)
		NetworkManager.send_chat_message("Sistem", "Ancient Stone Golem yenildi! +1 Kadim Golem Yumurtası & Çıkış portalı açıldı.")
		if not GameState.complete_quest_chapter(2):
			NetworkManager.send_chat_message("Sistem", "Not: Bölüm 2 görevi için önce Demirci Usta ile Bölüm 1'i tamamlayın.")
		var tw := create_tween()
		tw.tween_property(visual_root, "position:y", -4.5, 1.1).set_trans(Tween.TRANS_QUAD)
		tw.parallel().tween_property(visual_root, "rotation_degrees:x", 75.0, 1.1)
		tw.tween_callback(hide)


func _flash_hit() -> void:
	if visual_root == null:
		return
	var tw := create_tween()
	tw.tween_property(visual_root, "scale", Vector3(1.06, 0.94, 1.06), 0.07)
	tw.tween_property(visual_root, "scale", Vector3.ONE, 0.1)


func _set_rage_visuals() -> void:
	if core_mesh:
		var mat := StandardMaterial3D.new()
		mat.albedo_color = Color(1.0, 0.25, 0.15)
		mat.emission_enabled = true
		mat.emission = Color(1.0, 0.2, 0.08)
		mat.emission_energy_multiplier = 3.2
		core_mesh.material_override = mat
