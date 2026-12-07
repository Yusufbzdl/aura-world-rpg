extends Node3D
## 4 Kişilik Co-op Zindan Boss Savaşı (Ancient Stone Golem) — KayKit Zindan Mimarisi.

const DUNGEON_WALL: PackedScene = preload("res://assets/models/kaykit/dungeon/wall.gltf.glb")
const DUNGEON_WALL_ARCH: PackedScene = preload("res://assets/models/kaykit/dungeon/wall_arched.gltf.glb")
const DUNGEON_PILLAR: PackedScene = preload("res://assets/models/kaykit/dungeon/pillar_decorated.gltf.glb")
const DUNGEON_TORCH: PackedScene = preload("res://assets/models/kaykit/dungeon/torch_lit.gltf.glb")
const DUNGEON_CHEST: PackedScene = preload("res://assets/models/kaykit/dungeon/chest_gold.glb")
const DUNGEON_BARREL: PackedScene = preload("res://assets/models/kaykit/dungeon/barrel_large_decorated.gltf.glb")

@onready var player: PlayerController = $Player
@onready var companion: CompanionController = $Companion
@onready var boss: BossGolem = $BossGolem
@onready var boss_hp_bar: ProgressBar = %BossHPBar
@onready var boss_status_label: Label = %BossStatusLabel


const RIFT_RULES := [
	"Kural Taşı: Elemental Kombolar +%50 Hasar Verir!",
	"Kural Taşı: Kuluçka Hızı Bu Zindanda 2x Artırıldı!"
]
var active_rift_rule: String = ""


func _ready() -> void:
	_build_kaykit_dungeon_arena()
	active_rift_rule = RIFT_RULES[randi() % RIFT_RULES.size()]
	NetworkManager.send_chat_message("Parti/Zindan", active_rift_rule)

	if player and companion:
		player.companion = companion
		companion.target_player = player
		player.support_skill_cast.connect(_on_player_support_skill_cast)

	if boss:
		boss.hp_changed.connect(_on_boss_hp_changed)
		boss.boss_defeated.connect(_on_boss_defeated)
		_on_boss_hp_changed(boss.current_hp, boss.max_hp, boss.current_phase)


func _build_kaykit_dungeon_arena() -> void:
	var arena := Node3D.new()
	arena.name = "KayKitDungeonProps"
	add_child(arena)

	# Çevre taş duvarlar (20m yarıçapında kare zindan odası)
	for i in range(-5, 6):
		var offset := float(i) * 4.0
		var wall_scene := DUNGEON_WALL_ARCH if (i % 2 == 0) else DUNGEON_WALL
		_spawn_prop(arena, wall_scene, Vector3(offset, 0, -20.0), 0.0, 1.0, true)
		_spawn_prop(arena, wall_scene, Vector3(offset, 0, 20.0), 180.0, 1.0, true)
		_spawn_prop(arena, wall_scene, Vector3(-20.0, 0, offset), 90.0, 1.0, true)
		_spawn_prop(arena, wall_scene, Vector3(20.0, 0, offset), -90.0, 1.0, true)

	# Sütunlar ve yanan meşaleler
	var pillar_coords := [
		Vector3(-12, 0, -12), Vector3(12, 0, -12),
		Vector3(-12, 0, 0), Vector3(12, 0, 0),
		Vector3(-12, 0, 12), Vector3(12, 0, 12)
	]
	for p_pos in pillar_coords:
		_spawn_prop(arena, DUNGEON_PILLAR, p_pos, 0.0, 1.2, true)
		_spawn_prop(arena, DUNGEON_TORCH, p_pos + Vector3(0, 2.4, 0.7), 0.0, 1.2, false)
		var light := OmniLight3D.new()
		light.position = p_pos + Vector3(0, 2.8, 0.9)
		light.light_color = Color(1.0, 0.62, 0.25)
		light.omni_range = 14.0
		light.light_energy = 2.0
		arena.add_child(light)

	# Altın ganimet sandığı ve variller
	_spawn_prop(arena, DUNGEON_CHEST, Vector3(0, 0, -16.5), 0.0, 1.3, true)
	_spawn_prop(arena, DUNGEON_BARREL, Vector3(-16, 0, 16), 25.0, 1.2, true)
	_spawn_prop(arena, DUNGEON_BARREL, Vector3(16, 0, 16), -15.0, 1.2, true)


func _spawn_prop(parent: Node3D, scene: PackedScene, pos: Vector3, rot_y: float, sc: float, with_col: bool) -> void:
	if scene == null:
		return
	var inst := scene.instantiate() as Node3D
	if inst == null:
		return
	inst.position = pos
	inst.rotation_degrees.y = rot_y
	inst.scale = Vector3.ONE * sc
	parent.add_child(inst)
	if with_col:
		_apply_col(inst)


func _apply_col(node: Node) -> void:
	if node is MeshInstance3D:
		var mi := node as MeshInstance3D
		if mi.mesh:
			mi.create_convex_collision()
	for child in node.get_children():
		_apply_col(child)


func _on_player_support_skill_cast(_slot: int, support_tag: String) -> void:
	if boss == null or boss.current_hp <= 0:
		return
	var combo := ElementalCombo.evaluate_combo(support_tag, GameState.active_companion)
	var is_combo: bool = combo.get("triggered", false)
	var dmg: int = int(combo["damage"]) if is_combo else (GameState.active_companion.base_attack * 3 if GameState.active_companion else 120)
	var start_pos: Vector3 = companion.global_position if companion else (player.global_position + Vector3(0, 1.3, 0))
	var target_pos: Vector3 = boss.global_position + Vector3(0, 2.2, 0)

	SkillVFX.spawn_projectile_to_target(self, start_pos, target_pos, support_tag, is_combo, func():
		if is_combo:
			SoundFX.play_combo()
		if is_instance_valid(boss) and boss.current_hp > 0:
			var final_dmg := int(dmg * 1.5) if (is_combo and "Kombolar" in active_rift_rule) else dmg
			GameState.advance_egg_incubation(final_dmg * (2.0 if "2x" in active_rift_rule else 1.0))
			boss.take_damage(final_dmg, is_combo)
	)


func _on_boss_hp_changed(current_hp: int, max_hp: int, phase: int) -> void:
	boss_hp_bar.max_value = max_hp
	boss_hp_bar.value = current_hp
	boss_status_label.text = "ANCIENT STONE GOLEM (Faz %d) — %d / %d" % [phase, current_hp, max_hp]


func _on_boss_defeated() -> void:
	boss_status_label.text = "ANCIENT STONE GOLEM YENİLDİ! Çıkış Portalı Açıldı."
	var exit_portal := DungeonPortal.new()
	exit_portal.position = Vector3(0, 0, -10)
	add_child(exit_portal)
	exit_portal.setup("Aura Kalesi'ne Dönüş", "res://scenes/world/aura_world_hub.tscn")
