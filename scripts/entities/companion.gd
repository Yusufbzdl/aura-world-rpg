class_name CompanionController
extends CharacterBody3D
## Yoldaş AI: Gerçek 3D uçan kuş modeli (Parrot.glb) ve kanat çırpma animasyonu.

@export var follow_distance: float = 1.8
@export var hover_height: float = 1.65
@export var follow_speed: float = 8.5
@export var target_player_path: NodePath

var _time: float = 0.0
var _combat_timer: float = 1.5
var _heal_accum: float = 0.0
var _anim_player: AnimationPlayer

@onready var target_player: Node3D = get_node_or_null(target_player_path)
@onready var visual_root: Node3D = $VisualRoot


func _ready() -> void:
	_normalize_model_scale()
	_anim_player = _find_anim_player(visual_root)
	if _anim_player and _anim_player.get_animation_list().size() > 0:
		var anim_name := _anim_player.get_animation_list()[0]
		var anim := _anim_player.get_animation(anim_name)
		if anim:
			anim.loop_mode = Animation.LOOP_LINEAR
		_anim_player.play(anim_name)


func _normalize_model_scale() -> void:
	# Gerçek kuş boyutu (~0.55m kanat açıklığı)
	var max_extent := _get_max_mesh_extent(visual_root)
	if max_extent > 1.2:
		var factor := 0.55 / max_extent
		visual_root.scale = Vector3.ONE * factor


func _get_max_mesh_extent(node: Node) -> float:
	var best := 0.0
	if node is MeshInstance3D:
		var mi := node as MeshInstance3D
		if mi.mesh:
			var sz := mi.mesh.get_aabb().size
			best = max(best, max(sz.x, max(sz.y, sz.z)))
	for child in node.get_children():
		best = max(best, _get_max_mesh_extent(child))
	return best


func _find_anim_player(node: Node) -> AnimationPlayer:
	if node is AnimationPlayer:
		return node as AnimationPlayer
	for child in node.get_children():
		var found := _find_anim_player(child)
		if found:
			return found
	return null


func _physics_process(delta: float) -> void:
	_time += delta
	if target_player == null:
		return

	var mode := GameState.combat_mode
	var active_dist := 0.95 if mode == GameState.CompanionCombatMode.ARMOR_FUSION else follow_distance
	var active_height := 1.45 if mode == GameState.CompanionCombatMode.ARMOR_FUSION else hover_height
	var bob := sin(_time * 3.0) * 0.22
	var orbit_offset := Vector3(cos(_time * 1.4) * active_dist, active_height + bob, sin(_time * 1.4) * active_dist) if mode == GameState.CompanionCombatMode.SWARM else Vector3(active_dist, active_height + bob, -active_dist * 0.5)
	var desired_pos := target_player.global_position + orbit_offset
	var to_target := desired_pos - global_position
	var dist := to_target.length()

	if dist > 0.3:
		velocity = to_target.normalized() * min(follow_speed, dist * 4.5)
	else:
		velocity = Vector3.ZERO

	move_and_slide()
	var look_target := target_player.global_position + Vector3(0, 1.3, 0)
	var dir := look_target - global_position
	if dir.length_squared() > 0.01 and abs(dir.normalized().dot(Vector3.UP)) < 0.99:
		look_at(look_target, Vector3.UP)

	_process_companion_support(delta, mode)


func _process_companion_support(delta: float, mode: int) -> void:
	if mode == GameState.CompanionCombatMode.ARMOR_FUSION:
		if target_player is PlayerController:
			var p := target_player as PlayerController
			if p.hp > 0.0 and p.hp < p.max_hp:
				_heal_accum += delta * 8.0
				if _heal_accum >= 1.0:
					var heal: float = floorf(_heal_accum)
					_heal_accum -= heal
					p.hp = minf(p.max_hp, p.hp + heal)
					p.stats_changed.emit(p.hp, p.max_hp, p.stamina, p.max_stamina)
		return

	_combat_timer -= delta
	if _combat_timer > 0.0:
		return

	var base_atk := GameState.active_companion.base_attack if GameState.active_companion else 35
	if mode == GameState.CompanionCombatMode.VANGUARD:
		_combat_timer = 2.2
		var target_node := _find_nearest_enemy(15.0)
		if target_node and get_parent():
			var dmg := int(base_atk * 1.25)
			SkillVFX.spawn_projectile_to_target(get_parent(), global_position, target_node.global_position + Vector3(0, 1.1, 0), "water_vortex", false, func():
				if is_instance_valid(target_node) and target_node.has_method("take_damage"):
					target_node.take_damage(dmg, false)
			)
	elif mode == GameState.CompanionCombatMode.SWARM:
		_combat_timer = 3.0
		var enemies := _find_enemies_in_range(7.5)
		if not enemies.is_empty() and get_parent():
			SkillVFX.spawn_shockwave_ring(get_parent(), target_player.global_position + Vector3(0, 0.15, 0), 7.5, Color(0.25, 0.85, 1.0))
			var dmg := int(base_atk * 0.85)
			for e in enemies:
				if is_instance_valid(e) and e.has_method("take_damage"):
					e.take_damage(dmg, false)


func _find_nearest_enemy(max_range: float) -> Node3D:
	var best: Node3D = null
	var best_d := max_range
	for grp in ["wild_enemies", "boss_golem"]:
		for n in get_tree().get_nodes_in_group(grp):
			if n is Node3D and is_instance_valid(n):
				var d := target_player.global_position.distance_to((n as Node3D).global_position)
				if d < best_d:
					best_d = d
					best = n as Node3D
	return best


func _find_enemies_in_range(max_range: float) -> Array[Node3D]:
	var out: Array[Node3D] = []
	for grp in ["wild_enemies", "boss_golem"]:
		for n in get_tree().get_nodes_in_group(grp):
			if n is Node3D and is_instance_valid(n):
				if target_player.global_position.distance_to((n as Node3D).global_position) <= max_range:
					out.append(n as Node3D)
	return out
