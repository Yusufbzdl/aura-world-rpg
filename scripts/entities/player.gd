class_name PlayerController
extends CharacterBody3D
## Oyuncu karakteri: Doğru yön (-Z), gerçekçi yürüme/koşma/zıplama fiziği,
## skill sırasında kemik/vücut hareketi ve SpringArm3D omuz kamerası.

signal support_skill_cast(skill_slot: int, support_tag: String)
signal stats_changed(hp: float, max_hp: float, stamina: float, max_stamina: float)

const WALK_SPEED: float = 2.6
const JOG_SPEED: float = 5.2
const SPRINT_SPEED: float = 7.8
const MOUNT_SPEED: float = 14.5
const JUMP_VELOCITY: float = 7.6
const GRAVITY: float = 24.0
const COYOTE_MAX: float = 0.12
const AIR_CONTROL: float = 0.55

const DODGE_DISTANCE: float = 3.6
const DODGE_DURATION: float = 0.30
const DODGE_STAMINA_COST: float = 25.0
const SPRINT_STAMINA_PER_SEC: float = 12.0
const STAMINA_REGEN_PER_SEC: float = 18.0
const STAMINA_EXHAUST_DELAY: float = 2.0

const ZOOM_MIN: float = 2.4
const ZOOM_MAX: float = 7.0
const PITCH_MIN: float = deg_to_rad(-35.0)
const PITCH_MAX: float = deg_to_rad(25.0)

@export var mouse_sensitivity: float = 0.003
@export var companion_node_path: NodePath

var max_hp: float = 1000.0
var hp: float = 1000.0
var max_stamina: float = 100.0
var stamina: float = 100.0
var _stamina_delay_timer: float = 0.0

var _camera_pitch: float = deg_to_rad(-14.0)
var _target_zoom: float = 3.8

var _coyote_timer: float = 0.0
var _dodge_timer: float = 0.0
var _dodge_dir: Vector3 = Vector3.ZERO
var _invulnerable_timer: float = 0.0
var _parry_timer: float = 0.0
var _attack_anim_timer: float = 0.0
var _combo_step: int = 0
var _combo_reset_timer: float = 0.0
var _combo_cooldown: float = 0.0
var is_mounted: bool = false
var _fusion_aura_mesh: MeshInstance3D

var _anim_player: AnimationPlayer
var _skeleton: Skeleton3D
var _current_anim: String = ""
var _overhead_label: Label3D

@onready var companion: CompanionController = get_node_or_null(companion_node_path)
@onready var visual_root: Node3D = $VisualRoot
@onready var camera_rig: Node3D = $CameraRig
@onready var spring_arm: SpringArm3D = $CameraRig/SpringArm3D
@onready var camera: Camera3D = $CameraRig/SpringArm3D/Camera3D


func _ready() -> void:
	add_to_group("player")
	floor_max_angle = deg_to_rad(46.0)
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	camera_rig.rotation.x = _camera_pitch
	if spring_arm:
		spring_arm.add_excluded_object(get_rid())
		spring_arm.spring_length = _target_zoom

	GameState.class_changed.connect(_on_class_changed)
	GameState.currency_changed.connect(func(_g, _d, _s): _refresh_overhead_label())
	GameState.combat_mode_changed.connect(_on_combat_mode_changed)
	_create_overhead_label()
	_create_floating_egg_and_fusion()
	_setup_character_model()
	stats_changed.emit(hp, max_hp, stamina, max_stamina)


func _create_floating_egg_and_fusion() -> void:
	var egg_3d := FloatingEgg3D.new()
	egg_3d.position = Vector3(-0.72, 1.25, 0.25)
	add_child(egg_3d)

	var guide := QuestGuideArrow.new()
	guide.position = Vector3(0, 2.55, 0)
	add_child(guide)

	_fusion_aura_mesh = MeshInstance3D.new()
	var cap := CapsuleMesh.new()
	cap.radius = 0.56
	cap.height = 1.95
	_fusion_aura_mesh.mesh = cap
	_fusion_aura_mesh.position = Vector3(0, 0.95, 0)
	var f_mat := StandardMaterial3D.new()
	f_mat.albedo_color = Color(0.25, 0.82, 1.0, 0.24)
	f_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	f_mat.emission_enabled = true
	f_mat.emission = Color(0.25, 0.82, 1.0)
	f_mat.emission_energy_multiplier = 1.6
	_fusion_aura_mesh.material_override = f_mat
	_fusion_aura_mesh.visible = false
	add_child(_fusion_aura_mesh)


func _on_combat_mode_changed(new_mode: int) -> void:
	if _fusion_aura_mesh:
		_fusion_aura_mesh.visible = (new_mode == GameState.CompanionCombatMode.ARMOR_FUSION)


func _create_overhead_label() -> void:
	_overhead_label = Label3D.new()
	_overhead_label.position = Vector3(0, 2.2, 0)
	_overhead_label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_overhead_label.font_size = 36
	_overhead_label.outline_size = 6
	_overhead_label.modulate = Color(0.35, 0.90, 1.0)
	add_child(_overhead_label)
	_refresh_overhead_label()


func _refresh_overhead_label() -> void:
	if _overhead_label:
		_overhead_label.text = "%s • Lv.%d" % [GameState.player_name, GameState.player_level]


func _on_class_changed(_new_class: ClassData) -> void:
	_setup_character_model()


func _setup_character_model() -> void:
	visual_root.scale = Vector3.ONE
	visual_root.rotation = Vector3.ZERO
	_anim_player = _find_node_of_type(visual_root, "AnimationPlayer") as AnimationPlayer
	_skeleton = _find_node_of_type(visual_root, "Skeleton3D") as Skeleton3D
	_current_anim = ""
	if _anim_player:
		for anim_name in _anim_player.get_animation_list():
			var anim := _anim_player.get_animation(anim_name)
			if anim:
				anim.loop_mode = Animation.LOOP_LINEAR
		_play_anim("Idle", 1.0)


func _find_node_of_type(node: Node, type_name: String) -> Node:
	if node.get_class() == type_name:
		return node
	for child in node.get_children():
		var found := _find_node_of_type(child, type_name)
		if found:
			return found
	return null


func _play_attack_motion(support_tag: String) -> void:
	_attack_anim_timer = 0.45
	if _anim_player:
		_anim_player.pause()

	# Skile özel vücut hareketi
	var tw := create_tween()
	match support_tag:
		"water_vortex":
			tw.tween_property(visual_root, "rotation_degrees:y", 360.0, 0.40).from(0.0).set_trans(Tween.TRANS_CUBIC)
		"star_crystal":
			tw.tween_property(visual_root, "position:y", 0.35, 0.18).set_trans(Tween.TRANS_QUAD)
			tw.tween_property(visual_root, "position:y", 0.0, 0.24).set_trans(Tween.TRANS_BOUNCE)
		"flame_shield":
			tw.tween_property(visual_root, "position:y", -0.12, 0.10)
			tw.tween_property(visual_root, "position:y", 0.10, 0.14)
			tw.tween_property(visual_root, "position:y", 0.0, 0.18)
		_:
			tw.tween_property(visual_root, "rotation_degrees:y", -28.0, 0.10).set_trans(Tween.TRANS_QUAD)
			tw.parallel().tween_property(visual_root, "position:z", -0.28, 0.10)
			tw.tween_property(visual_root, "rotation_degrees:y", 24.0, 0.14).set_trans(Tween.TRANS_QUAD)
			tw.tween_property(visual_root, "rotation_degrees:y", 0.0, 0.18)
			tw.parallel().tween_property(visual_root, "position:z", 0.0, 0.18)

	# Gerçek Soldier.glb kemik adları: RightArm, LeftArm, RightForeArm, LeftForeArm
	if _skeleton:
		var r_arm := _skeleton.find_bone("RightArm")
		var l_arm := _skeleton.find_bone("LeftArm")
		var r_angle := deg_to_rad(-105.0)
		var l_angle := deg_to_rad(-65.0)
		if support_tag == "star_crystal":
			r_angle = deg_to_rad(-145.0)
			l_angle = deg_to_rad(-145.0)
		elif support_tag == "water_vortex":
			r_angle = deg_to_rad(-85.0)
			l_angle = deg_to_rad(-85.0)
		elif support_tag == "flame_shield":
			r_angle = deg_to_rad(-120.0)
			l_angle = deg_to_rad(-45.0)

		if r_arm != -1:
			var base_r := _skeleton.get_bone_pose_rotation(r_arm)
			var swing_r := base_r * Quaternion(Vector3.RIGHT, r_angle)
			var btw := create_tween()
			btw.tween_method(func(q: Quaternion): _skeleton.set_bone_pose_rotation(r_arm, q), base_r, swing_r, 0.14)
			btw.tween_method(func(q: Quaternion): _skeleton.set_bone_pose_rotation(r_arm, q), swing_r, base_r, 0.28)
		if l_arm != -1:
			var base_l := _skeleton.get_bone_pose_rotation(l_arm)
			var swing_l := base_l * Quaternion(Vector3.RIGHT, l_angle)
			var ltw := create_tween()
			ltw.tween_method(func(q: Quaternion): _skeleton.set_bone_pose_rotation(l_arm, q), base_l, swing_l, 0.14)
			ltw.tween_method(func(q: Quaternion): _skeleton.set_bone_pose_rotation(l_arm, q), swing_l, base_l, 0.28)


func _play_anim(target_name: String, speed_scale: float = 1.0) -> void:
	if _anim_player == null or _attack_anim_timer > 0.0:
		return
	_anim_player.speed_scale = speed_scale
	if _current_anim == target_name:
		return
	var list := _anim_player.get_animation_list()
	var key := target_name.to_lower()
	for anim_name in list:
		if anim_name.to_lower() == key or anim_name.to_lower().begins_with(key):
			_anim_player.play(anim_name, 0.16)
			_current_anim = target_name
			return


func _unhandled_input(event: InputEvent) -> void:
	var hud := get_parent().get_node_or_null("HUD") if get_parent() else null
	var modal_open := false
	if hud and hud.has_method("has_open_modal"):
		modal_open = hud.has_open_modal()

	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_TAB or event.keycode == KEY_ESCAPE:
			if modal_open and hud.has_method("close_all_modals"):
				hud.close_all_modals()
				Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
			else:
				var is_cap := Input.mouse_mode == Input.MOUSE_MODE_CAPTURED
				Input.mouse_mode = Input.MOUSE_MODE_VISIBLE if is_cap else Input.MOUSE_MODE_CAPTURED
			return
		if event.keycode == KEY_CTRL:
			_try_dodge()
		elif event.keycode == KEY_F:
			_cycle_combat_mode()

	if modal_open:
		return

	var captured := Input.mouse_mode == Input.MOUSE_MODE_CAPTURED
	if event is InputEventMouseButton and event.pressed:
		if not captured and event.button_index == MOUSE_BUTTON_LEFT:
			Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
			return
		if event.button_index == MOUSE_BUTTON_WHEEL_UP:
			_target_zoom = clampf(_target_zoom - 0.45, ZOOM_MIN, ZOOM_MAX)
		elif event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			_target_zoom = clampf(_target_zoom + 0.45, ZOOM_MIN, ZOOM_MAX)
		elif event.button_index == MOUSE_BUTTON_RIGHT and captured:
			_try_dodge()
		elif event.button_index == MOUSE_BUTTON_LEFT and captured:
			_perform_melee_combo()

	if event is InputEventMouseMotion:
		if captured or Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT):
			rotate_y(-event.relative.x * mouse_sensitivity)
			_camera_pitch = clampf(_camera_pitch - event.relative.y * mouse_sensitivity, PITCH_MIN, PITCH_MAX)
			camera_rig.rotation.x = _camera_pitch

	if event.is_action_pressed("skill_1"):
		cast_support_skill(1, "water_vortex")
	elif event.is_action_pressed("skill_2"):
		cast_support_skill(2, "flame_shield")
	elif event.is_action_pressed("skill_3"):
		cast_support_skill(3, "shield_wall")
	elif event.is_action_pressed("skill_4"):
		cast_support_skill(4, "star_crystal")
	elif event.is_action_pressed("skill_q"):
		_trigger_parry()
	elif event.is_action_pressed("skill_e"):
		_toggle_mount_flight()


func _trigger_parry() -> void:
	if _parry_timer > 0.0:
		return
	_parry_timer = 0.50
	SoundFX.play_skill()
	if get_parent():
		SkillVFX.spawn_skill_particles(get_parent(), global_position + Vector3(0, 1.0, 0), "mark_target", 18)


func _cycle_combat_mode() -> void:
	var next := (int(GameState.combat_mode) + 1) % 3
	GameState.set_combat_mode(next as GameState.CompanionCombatMode)
	var names := ["Öncü Mod (Boss Tanklama)", "Sürü Modu (Alan Kontrolü)", "Zırh Füzyonu (Yansıtma & Savunma)"]
	NetworkManager.send_chat_message("Sistem", "Çağrı Modu Değişti: %s" % names[next])


func _toggle_mount_flight() -> void:
	if GameState.active_companion == null or not GameState.active_companion.can_fly_or_mount():
		NetworkManager.send_chat_message("Sistem", "Binek/Uçuş modu için B+ veya üzeri derecede yoldaş gerekir!")
		return
	is_mounted = not is_mounted
	SkillVFX.spawn_skill_particles(get_parent(), global_position + Vector3(0, 1.0, 0), "water_vortex", 24)
	NetworkManager.send_chat_message(
		"Sistem",
		"Yoldaş Binek/Uçuş Modu Açık (14.5 m/s)!" if is_mounted else "Yoldaş Binek/Uçuş Modu Kapatıldı."
	)


func _try_dodge() -> void:
	if _dodge_timer > 0.0 or stamina < DODGE_STAMINA_COST:
		return
	stamina = maxf(0.0, stamina - DODGE_STAMINA_COST)
	if stamina <= 0.0:
		_stamina_delay_timer = STAMINA_EXHAUST_DELAY
	_dodge_timer = DODGE_DURATION
	_invulnerable_timer = 0.20
	if get_parent():
		SkillVFX.spawn_shockwave_ring(get_parent(), global_position + Vector3(0, 0.15, 0), 1.8, Color(0.35, 0.85, 1.0))

	var input_dir := _get_move_input()
	if input_dir.length() > 0.05:
		_dodge_dir = (global_transform.basis * Vector3(input_dir.x, 0, input_dir.y)).normalized()
	else:
		_dodge_dir = -global_transform.basis.z.normalized()


func _get_move_input() -> Vector2:
	var v := Vector2.ZERO
	v.x = Input.get_action_strength("move_right") - Input.get_action_strength("move_left")
	v.y = Input.get_action_strength("move_backward") - Input.get_action_strength("move_forward")
	return v


func _physics_process(delta: float) -> void:
	if spring_arm:
		spring_arm.spring_length = lerpf(spring_arm.spring_length, _target_zoom, clampf(delta * 10.0, 0.0, 1.0))

	if _invulnerable_timer > 0.0:
		_invulnerable_timer -= delta
	if _parry_timer > 0.0:
		_parry_timer -= delta
	if _combo_reset_timer > 0.0:
		_combo_reset_timer -= delta
	if _combo_cooldown > 0.0:
		_combo_cooldown -= delta
	if _attack_anim_timer > 0.0:
		_attack_anim_timer -= delta
		if _attack_anim_timer <= 0.0:
			_current_anim = ""

	if is_on_floor():
		_coyote_timer = COYOTE_MAX
	else:
		_coyote_timer = maxf(0.0, _coyote_timer - delta)
		velocity.y -= GRAVITY * delta

	var hud := get_parent().get_node_or_null("HUD") if get_parent() else null
	if hud and hud.has_method("has_open_modal") and hud.has_open_modal():
		velocity.x = move_toward(velocity.x, 0.0, 32.0 * delta)
		velocity.z = move_toward(velocity.z, 0.0, 32.0 * delta)
		_play_anim("Idle", 1.0)
		stats_changed.emit(hp, max_hp, stamina, max_stamina)
		move_and_slide()
		return

	if Input.is_action_just_pressed("ui_accept") and _coyote_timer > 0.0:
		velocity.y = JUMP_VELOCITY
		_coyote_timer = 0.0

	var input_dir := _get_move_input()
	var direction := (global_transform.basis * Vector3(input_dir.x, 0, input_dir.y)).normalized()

	var is_sprinting := Input.is_key_pressed(KEY_SHIFT) and direction.length() > 0.05 and stamina > 0.0 and _stamina_delay_timer <= 0.0
	var is_walking := Input.is_key_pressed(KEY_ALT)

	if _dodge_timer > 0.0:
		_dodge_timer -= delta
		var dodge_speed := DODGE_DISTANCE / DODGE_DURATION
		velocity.x = _dodge_dir.x * dodge_speed
		velocity.z = _dodge_dir.z * dodge_speed
	else:
		var target_speed := JOG_SPEED
		if is_mounted:
			target_speed = MOUNT_SPEED
		elif is_sprinting:
			target_speed = SPRINT_SPEED
			stamina = maxf(0.0, stamina - SPRINT_STAMINA_PER_SEC * delta)
			if stamina <= 0.0:
				_stamina_delay_timer = STAMINA_EXHAUST_DELAY
		elif is_walking:
			target_speed = WALK_SPEED

		var control := 1.0 if is_on_floor() else AIR_CONTROL
		var accel := 34.0 * control * delta
		if direction.length() > 0.05:
			velocity.x = move_toward(velocity.x, direction.x * target_speed, accel)
			velocity.z = move_toward(velocity.z, direction.z * target_speed, accel)
			if is_walking and not is_mounted:
				_play_anim("Walk", 1.0)
			else:
				_play_anim("Run", 1.6 if is_mounted else (1.25 if is_sprinting else 0.92))
		else:
			velocity.x = move_toward(velocity.x, 0.0, 32.0 * control * delta)
			velocity.z = move_toward(velocity.z, 0.0, 32.0 * control * delta)
			_play_anim("Idle", 1.0)

	if not is_sprinting and _dodge_timer <= 0.0:
		if _stamina_delay_timer > 0.0:
			_stamina_delay_timer -= delta
		elif stamina < max_stamina:
			stamina = minf(max_stamina, stamina + STAMINA_REGEN_PER_SEC * delta)

	if camera:
		var target_fov := 80.0 if is_mounted else (76.0 if is_sprinting else 70.0)
		camera.fov = lerpf(camera.fov, target_fov, clampf(delta * 8.0, 0.0, 1.0))

	stats_changed.emit(hp, max_hp, stamina, max_stamina)
	move_and_slide()


func take_damage(amount: float, attacker: Node = null) -> void:
	if _parry_timer > 0.0:
		_parry_timer = 0.0
		SoundFX.play_combo()
		GameState.extract_essence("Kopyalama Özü", 1)
		GameState.advance_egg_incubation(250.0)
		if get_parent():
			SkillVFX.spawn_skill_particles(get_parent(), global_position + Vector3(0, 1.1, 0), "mark_target", 36)
			SkillVFX.spawn_shockwave_ring(get_parent(), global_position + Vector3(0, 0.15, 0), 3.0, Color(1.0, 0.85, 0.22))
		NetworkManager.send_chat_message("Sistem", "AURA REZONANS BLOĞU (PARRY)! Hasar sıfırlandı, Kopyalama Özü çıkarıldı!")
		return
	if _invulnerable_timer > 0.0 or hp <= 0.0:
		return
	var is_fusion := GameState.combat_mode == GameState.CompanionCombatMode.ARMOR_FUSION
	var final_dmg := amount * (0.5 if is_fusion else 1.0)
	if is_fusion and attacker and is_instance_valid(attacker) and attacker.has_method("take_damage"):
		attacker.take_damage(int(amount * 0.45), false)
	hp = maxf(0.0, hp - final_dmg)
	if get_parent() and final_dmg >= 1.0:
		SkillVFX.spawn_damage_number(get_parent(), global_position + Vector3(0, 2.1, 0), int(final_dmg), false, true)
	GameState.advance_egg_incubation(final_dmg)
	if hp <= 0.0:
		hp = max_hp
		global_position = Vector3(0, 0.5, 4)
		NetworkManager.send_chat_message("Sistem", "Yenildiniz! Başkent Aura Kalesi'ne döndürüldünüz.")
	stats_changed.emit(hp, max_hp, stamina, max_stamina)


func _perform_melee_combo() -> void:
	if _combo_cooldown > 0.0:
		return
	_combo_cooldown = 0.28
	_combo_step = (_combo_step % 3) + 1 if _combo_reset_timer > 0.0 else 1
	_combo_reset_timer = 1.15

	SoundFX.play_skill()
	var tag := "water_vortex" if _combo_step == 3 else ("flame_shield" if _combo_step == 2 else "shield_wall")
	_play_attack_motion(tag)

	var forward := -global_transform.basis.z.normalized()
	if get_parent():
		SkillVFX.spawn_weapon_slash(get_parent(), global_position, forward, tag)

	var hit_center := global_position + forward * 1.8
	var dmg := int((135 if _combo_step == 3 else 70) * GameState.get_attack_multiplier())

	for e in get_tree().get_nodes_in_group("wild_enemies"):
		if e is WildEnemy and is_instance_valid(e):
			if (e as WildEnemy).global_position.distance_to(hit_center) <= 3.6:
				(e as WildEnemy).take_damage(dmg, _combo_step == 3)
				if get_parent():
					SkillVFX.spawn_skill_particles(get_parent(), (e as WildEnemy).global_position + Vector3(0, 1.0, 0), tag, 18)

	for b in get_tree().get_nodes_in_group("boss_golem"):
		if b is BossGolem and is_instance_valid(b):
			if (b as BossGolem).global_position.distance_to(hit_center) <= 4.8:
				(b as BossGolem).take_damage(dmg, _combo_step == 3)
				if get_parent():
					SkillVFX.spawn_skill_particles(get_parent(), (b as BossGolem).global_position + Vector3(0, 1.8, 0), tag, 22)


func cast_support_skill(slot: int, support_tag: String) -> void:
	SoundFX.play_skill()
	_play_attack_motion(support_tag)
	if get_parent():
		var forward := -global_transform.basis.z.normalized()
		SkillVFX.spawn_weapon_slash(get_parent(), global_position, forward, support_tag)
		SkillVFX.spawn_skill_particles(get_parent(), global_position + Vector3(0, 1.0, 0), support_tag, 42)
	support_skill_cast.emit(slot, support_tag)
