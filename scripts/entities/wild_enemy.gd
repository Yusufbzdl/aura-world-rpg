class_name WildEnemy
extends CharacterBody3D
## Açık dünya canavarları: Rün Golemi, Kristal Elemental ve Animasyonlu Yağmacılar.

enum MonsterKind { RUNE_GOLEM, CRYSTAL_ELEMENTAL, DARK_RAIDER }

var enemy_name: String = "Rün Golemi"
var enemy_level: int = 1
var max_hp: int = 360
var current_hp: int = 360
var attack_damage: int = 45
var monster_kind: MonsterKind = MonsterKind.RUNE_GOLEM

var _spawn_pos: Vector3
var _patrol_angle: float = 0.0
var _attack_cooldown: float = 0.0
var _gravity: float = 24.0
var _hp_label: Label3D
var _visual_root: Node3D
var _anim_player: AnimationPlayer
var _current_anim: String = ""
var _is_dead: bool = false
var _bob_time: float = 0.0


func setup(p_name: String, p_hp: int, p_kind: MonsterKind, p_level: int = 1) -> void:
	enemy_name = p_name
	enemy_level = max(1, p_level)
	monster_kind = p_kind
	max_hp = int(p_hp * (1.0 + float(enemy_level - 1) * 0.25))
	current_hp = max_hp
	attack_damage = 30 + (enemy_level * 8)
	add_to_group("wild_enemies")

	var col := CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = 0.65 if p_kind == MonsterKind.RUNE_GOLEM else 0.48
	cap.height = 2.2 if p_kind == MonsterKind.RUNE_GOLEM else 1.85
	col.shape = cap
	col.position = Vector3(0, cap.height * 0.5, 0)
	add_child(col)

	_visual_root = Node3D.new()
	add_child(_visual_root)

	match p_kind:
		MonsterKind.RUNE_GOLEM:
			_build_rune_golem_visual()
		MonsterKind.CRYSTAL_ELEMENTAL:
			_build_crystal_elemental_visual()
		MonsterKind.DARK_RAIDER:
			_build_raider_visual()

	_hp_label = Label3D.new()
	_hp_label.position = Vector3(0, 2.75 if p_kind == MonsterKind.RUNE_GOLEM else 2.35, 0)
	_hp_label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_hp_label.font_size = 34
	_hp_label.outline_size = 6
	_hp_label.modulate = Color(1.0, 0.32, 0.32)
	add_child(_hp_label)
	_refresh_label()


func _build_rune_golem_visual() -> void:
	var stone := StandardMaterial3D.new()
	stone.albedo_color = Color(0.28, 0.30, 0.34)
	stone.roughness = 0.9

	var rune := StandardMaterial3D.new()
	rune.albedo_color = Color(1.0, 0.32, 0.15)
	rune.emission_enabled = true
	rune.emission = Color(1.0, 0.28, 0.10)
	rune.emission_energy_multiplier = 2.4

	_add_part(Vector3(0, 1.35, 0), Vector3(1.15, 1.15, 0.75), stone) # Gövde
	_add_part(Vector3(0, 1.4, -0.38), Vector3(0.35, 0.35, 0.12), rune) # Göğüs rünü
	_add_part(Vector3(0, 2.15, 0), Vector3(0.58, 0.55, 0.55), stone) # Baş
	_add_part(Vector3(-0.15, 2.2, -0.28), Vector3(0.14, 0.08, 0.08), rune) # Sol göz
	_add_part(Vector3(0.15, 2.2, -0.28), Vector3(0.14, 0.08, 0.08), rune) # Sağ göz
	_add_part(Vector3(-0.82, 1.25, 0), Vector3(0.4, 1.1, 0.4), stone) # Sol kol
	_add_part(Vector3(0.82, 1.25, 0), Vector3(0.4, 1.1, 0.4), stone) # Sağ kol
	_add_part(Vector3(-0.34, 0.42, 0), Vector3(0.42, 0.84, 0.45), stone) # Sol bacak
	_add_part(Vector3(0.34, 0.42, 0), Vector3(0.42, 0.84, 0.45), stone) # Sağ bacak


func _build_crystal_elemental_visual() -> void:
	var cry := StandardMaterial3D.new()
	cry.albedo_color = Color(0.55, 0.22, 0.95)
	cry.emission_enabled = true
	cry.emission = Color(0.55, 0.20, 1.0)
	cry.emission_energy_multiplier = 2.2

	var dark := StandardMaterial3D.new()
	dark.albedo_color = Color(0.14, 0.12, 0.22)
	dark.roughness = 0.6

	_add_part(Vector3(0, 1.4, 0), Vector3(0.75, 1.25, 0.75), cry, Vector3(0, 45, 0))
	_add_part(Vector3(-0.65, 1.45, 0), Vector3(0.28, 0.7, 0.28), dark, Vector3(0, 0, 20))
	_add_part(Vector3(0.65, 1.45, 0), Vector3(0.28, 0.7, 0.28), dark, Vector3(0, 0, -20))


func _build_raider_visual() -> void:
	var packed := load("res://assets/characters/Soldier.glb") as PackedScene
	if packed:
		var inst := packed.instantiate() as Node3D
		_visual_root.add_child(inst)
		_anim_player = _find_ap(inst)
		if _anim_player:
			for aname in _anim_player.get_animation_list():
				var anim := _anim_player.get_animation(aname)
				if anim:
					anim.loop_mode = Animation.LOOP_LINEAR
			_play_anim("Idle")


func _add_part(pos: Vector3, sz: Vector3, mat: Material, rot_deg: Vector3 = Vector3.ZERO) -> void:
	var mi := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = sz
	mi.mesh = box
	mi.material_override = mat
	mi.position = pos
	mi.rotation_degrees = rot_deg
	_visual_root.add_child(mi)


func _find_ap(node: Node) -> AnimationPlayer:
	if node is AnimationPlayer:
		return node as AnimationPlayer
	for c in node.get_children():
		var found := _find_ap(c)
		if found:
			return found
	return null


func _play_anim(target: String) -> void:
	if _anim_player == null or _current_anim == target:
		return
	for aname in _anim_player.get_animation_list():
		if aname.to_lower().begins_with(target.to_lower()):
			_anim_player.play(aname, 0.15)
			_current_anim = target
			return


func _ready() -> void:
	_spawn_pos = global_position


func _physics_process(delta: float) -> void:
	if _is_dead:
		return
	_bob_time += delta
	if _visual_root and monster_kind != MonsterKind.DARK_RAIDER:
		_visual_root.position.y = sin(_bob_time * 3.5) * (0.14 if monster_kind == MonsterKind.CRYSTAL_ELEMENTAL else 0.05)
		if monster_kind == MonsterKind.CRYSTAL_ELEMENTAL:
			_visual_root.rotation.y += delta * 1.4

	if not is_on_floor():
		velocity.y -= _gravity * delta

	if _attack_cooldown > 0.0:
		_attack_cooldown -= delta

	var player := get_tree().get_first_node_in_group("player") as PlayerController
	if player and global_position.distance_to(player.global_position) < 12.0:
		var dir := player.global_position - global_position
		dir.y = 0
		var dist := dir.length()
		if dist > 1.8:
			var move_dir := dir.normalized()
			velocity.x = move_dir.x * 3.8
			velocity.z = move_dir.z * 3.8
			look_at(global_position + move_dir, Vector3.UP)
			_play_anim("Run")
		else:
			velocity.x = 0.0
			velocity.z = 0.0
			_play_anim("Idle")
			if _attack_cooldown <= 0.0:
				_attack_cooldown = 2.0
				_telegraph_attack(player)
	else:
		_patrol_angle += delta * 0.7
		var target := _spawn_pos + Vector3(cos(_patrol_angle) * 4.0, 0, sin(_patrol_angle) * 4.0)
		var dir := target - global_position
		dir.y = 0
		if dir.length() > 0.4:
			var move_dir := dir.normalized()
			velocity.x = move_dir.x * 2.0
			velocity.z = move_dir.z * 2.0
			look_at(global_position + move_dir, Vector3.UP)
			_play_anim("Walk")
		else:
			velocity.x = 0.0
			velocity.z = 0.0
			_play_anim("Idle")

	move_and_slide()


func take_damage(amount: int, is_combo: bool = false) -> void:
	if _is_dead:
		return
	var actual_dmg := amount
	if monster_kind == MonsterKind.RUNE_GOLEM and GameState.combat_mode == GameState.CompanionCombatMode.VANGUARD:
		actual_dmg = int(amount * 1.25) # Öncü Mod: Tek hedef boss/golem bonus
	elif monster_kind == MonsterKind.CRYSTAL_ELEMENTAL and GameState.combat_mode == GameState.CompanionCombatMode.SWARM:
		actual_dmg = int(amount * 1.30) # Sürü Modu: Elemental alan/sürü bonusu

	current_hp = max(0, current_hp - actual_dmg)
	GameState.advance_egg_incubation(actual_dmg)
	_refresh_label()
	_trigger_hit_feedback(actual_dmg, is_combo)

	if is_combo:
		NetworkManager.send_chat_message("Bölge", "ELEMENTAL COMBO! %s düşmanına %d hasar!" % [enemy_name, actual_dmg])

	if current_hp == 0:
		_is_dead = true
		var is_elite := enemy_name.contains("Elit")
		var xp_rew := (80 if is_elite else 40) + (enemy_level * 12)
		var gold_rew := (70 if is_elite else 30) + (enemy_level * 10)
		var cry_rew := 2 if is_elite else 1
		var essence_type := "Yansıtma Özü"
		if monster_kind == MonsterKind.CRYSTAL_ELEMENTAL:
			essence_type = "Çoğalma Özü"
		elif monster_kind == MonsterKind.DARK_RAIDER:
			essence_type = "Kopyalama Özü"
		elif is_elite:
			essence_type = "Mutasyon Çekirdeği"

		GameState.gold += gold_rew
		GameState.add_inventory_item("moon_crystal", "Ay Kristali", "Malzeme", 0, cry_rew)
		GameState.extract_essence(essence_type, 1)
		if is_elite:
			GameState.add_spare_egg("Elit Aura Yumurtası", AuraEggData.AuraElement.MUTATION_CRIMSON)
			GameState.complete_quest_chapter(6)
		GameState.grant_xp(xp_rew)
		NetworkManager.send_chat_message("Sistem", "%s yenildi! (+%d XP, +%d Altın, +1 %s)" % [enemy_name, xp_rew, gold_rew, essence_type])
		queue_free()


func _refresh_label() -> void:
	if _hp_label:
		_hp_label.text = "%s [Lv.%d]\n%d / %d HP" % [enemy_name, enemy_level, current_hp, max_hp]


func _trigger_hit_feedback(dmg: int, is_combo: bool) -> void:
	if get_parent():
		SkillVFX.spawn_damage_number(get_parent(), global_position + Vector3(0, 2.0, 0), dmg, is_combo)
	if _visual_root:
		var tw := create_tween()
		tw.tween_property(_visual_root, "scale", Vector3.ONE * 1.12, 0.06)
		tw.tween_property(_visual_root, "scale", Vector3.ONE, 0.12)
	var player := get_tree().get_first_node_in_group("player") as Node3D
	if player:
		var away := (global_position - player.global_position)
		away.y = 0.0
		if away.length_squared() > 0.01:
			velocity += away.normalized() * 4.5


func _telegraph_attack(player: PlayerController) -> void:
	if get_parent() == null or player == null:
		return
	var ring := MeshInstance3D.new()
	var cyl := CylinderMesh.new()
	cyl.top_radius = 1.85
	cyl.bottom_radius = 1.85
	cyl.height = 0.05
	ring.mesh = cyl
	ring.position = Vector3(global_position.x, global_position.y + 0.06, global_position.z)
	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.albedo_color = Color(1.0, 0.18, 0.18, 0.35)
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	ring.material_override = mat
	get_parent().add_child(ring)

	var tw := ring.create_tween()
	tw.tween_property(mat, "albedo_color:a", 0.78, 0.50)
	tw.tween_callback(func():
		if not _is_dead and is_instance_valid(self) and is_instance_valid(player):
			if global_position.distance_to(player.global_position) <= 2.6:
				player.take_damage(attack_damage, self)
		if is_instance_valid(ring):
			ring.queue_free()
	)
