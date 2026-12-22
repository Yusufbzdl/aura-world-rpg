extends Node3D
## Başkent Aura Kalesi & Uçsuz Bucaksız Sonsuz Açık Dünya (Chunk Streaming).
## Oyuncu nereye giderse gitsin arazi, tepeler, ormanlar, kayalar ve kristaller kesintisiz devam eder.

@onready var player: PlayerController = $Player
@onready var companion: CompanionController = $Companion
@onready var world_props: Node3D = $WorldProps
@onready var sun_light: DirectionalLight3D = $DirectionalLight3D
@onready var world_env: WorldEnvironment = $WorldEnvironment

const SCENE_BOULDER: PackedScene = preload("res://assets/models/boulder_01/boulder_01.gltf")
const SCENE_BARREL: PackedScene = preload("res://assets/models/Barrel_01/Barrel_01.gltf")
const SCENE_LANTERN: PackedScene = preload("res://assets/models/Lantern_01/Lantern_01.gltf")
const SCENE_FERN: PackedScene = preload("res://assets/models/fern_02/fern_02.gltf")
const SCENE_STUMP: PackedScene = preload("res://assets/models/tree_stump_01/tree_stump_01.gltf")
const SCENE_FIRE_PIT: PackedScene = preload("res://assets/models/stone_fire_pit/stone_fire_pit.gltf")
const SCENE_CHEST: PackedScene = preload("res://assets/models/treasure_chest/treasure_chest.gltf")
const SCENE_CRATE: PackedScene = preload("res://assets/models/wooden_crate_01/wooden_crate_01.gltf")
const SCENE_TABLE: PackedScene = preload("res://assets/models/WoodenTable_01/WoodenTable_01.gltf")
const SCENE_CHAIR: PackedScene = preload("res://assets/models/WoodenChair_01/WoodenChair_01.gltf")
const SCENE_BED: PackedScene = preload("res://assets/models/GothicBed_01/GothicBed_01.gltf")
const SCENE_BOOKSHELF: PackedScene = preload("res://assets/models/wooden_bookshelf_worn/wooden_bookshelf_worn.gltf")
const SCENE_SHIELD: PackedScene = preload("res://assets/models/kite_shield/kite_shield.gltf")

const CHUNK_SIZE: float = 48.0
const CHUNK_SUBDIVS: int = 12
const VIEW_RADIUS: int = 2 # 5x5 = 25 aktif chunk (yüksek FPS + sonsuz akış)
const VILLAGE_FLAT_RADIUS: float = 52.0

var _terrain_noise: FastNoiseLite
var _loaded_chunks: Dictionary = {} # Vector2i -> Node3D
var _pending_chunks: Array[Vector2i] = []
var _last_player_chunk: Vector2i = Vector2i(999999, 999999)

var _mat_dirt: StandardMaterial3D
var _mat_grass: StandardMaterial3D
var _mat_stone: StandardMaterial3D
var _mat_stone_dark: StandardMaterial3D
var _mat_water: StandardMaterial3D
var _mat_wood: StandardMaterial3D
var _mat_wall: StandardMaterial3D
var _mat_roof: StandardMaterial3D
var _mat_crystal: StandardMaterial3D
var _mat_forge: StandardMaterial3D
var _mat_window: StandardMaterial3D
var _mat_foliage: StandardMaterial3D
var _mat_bark: StandardMaterial3D
var _day_time: float = 0.22 # Sabah/öğle parlak başlangıç


func _ready() -> void:
	if player and companion:
		player.companion = companion
		companion.target_player = player
		player.support_skill_cast.connect(_on_player_support_skill_cast)
	GameState.teleport_requested.connect(_on_teleport_requested)

	_init_noise()
	_init_materials()
	_build_village_center()
	_build_aura_citadel_landmark()
	_spawn_sky_seal_shrine()
	_update_chunks(true)

	if not GameState.story_intro_shown:
		GameState.story_intro_shown = true
		NetworkManager.send_chat_message("Hikâye", "AURA ÇEKİRDEĞİNİN UYANIŞI: Gökyüzü Mührü çatladı! [J] ile Hikâye Günlüğü'nü açabilir, sarı oku takip ederek Bölüm 1 için Demirci Usta'ya gidebilirsin.")


func _on_player_support_skill_cast(_slot: int, support_tag: String) -> void:
	if player == null:
		return
	var nearest: WildEnemy = null
	var best_dist := 18.0
	for e in get_tree().get_nodes_in_group("wild_enemies"):
		if e is WildEnemy and is_instance_valid(e):
			var d := player.global_position.distance_to((e as WildEnemy).global_position)
			if d < best_dist:
				best_dist = d
				nearest = e as WildEnemy

	if nearest == null:
		return
	var combo := ElementalCombo.evaluate_combo(support_tag, GameState.active_companion)
	var is_combo: bool = combo.get("triggered", false)
	var dmg: int = int(combo["damage"]) if is_combo else (GameState.active_companion.base_attack * 2 if GameState.active_companion else 95)
	var start_pos := companion.global_position if companion else (player.global_position + Vector3(0, 1.3, 0))
	var target_pos := nearest.global_position + Vector3(0, 1.2, 0)
	SkillVFX.spawn_projectile_to_target(self, start_pos, target_pos, support_tag, is_combo, func():
		if is_instance_valid(nearest):
			nearest.take_damage(dmg, is_combo)
	)


func _on_teleport_requested(target_pos: Vector3) -> void:
	if player:
		player.global_position = target_pos
		_update_chunks(true)


func _process(delta: float) -> void:
	_update_day_night_cycle(delta)
	_update_chunks(false)
	# Kare başına en fazla 2 yeni chunk üret (takılmasız sonsuz keşif)
	var built := 0
	while not _pending_chunks.is_empty() and built < 2:
		var coord: Vector2i = _pending_chunks.pop_front()
		if not _loaded_chunks.has(coord):
			_create_chunk(coord)
			built += 1


func _init_noise() -> void:
	_terrain_noise = FastNoiseLite.new()
	_terrain_noise.seed = 202604
	_terrain_noise.noise_type = FastNoiseLite.TYPE_SIMPLEX_SMOOTH
	_terrain_noise.frequency = 0.0085
	_terrain_noise.fractal_octaves = 4
	_terrain_noise.fractal_lacunarity = 2.0
	_terrain_noise.fractal_gain = 0.45


func get_terrain_height(wx: float, wz: float) -> float:
	var dist := Vector2(wx, wz).length()
	if dist <= VILLAGE_FLAT_RADIUS:
		return 0.0
	var blend := clampf((dist - VILLAGE_FLAT_RADIUS) / 28.0, 0.0, 1.0)
	var raw := _terrain_noise.get_noise_2d(wx, wz)
	var height := (raw * 18.0) + maxf(0.0, raw) * 14.0
	return height * blend


func _update_chunks(immediate: bool) -> void:
	if player == null:
		return
	var pc := Vector2i(
		int(floor(player.global_position.x / CHUNK_SIZE)),
		int(floor(player.global_position.z / CHUNK_SIZE))
	)
	if pc == _last_player_chunk and not immediate:
		return
	_last_player_chunk = pc

	# Uzaklaşan chunk'ları bellekten kaldır
	var to_remove: Array[Vector2i] = []
	for coord in _loaded_chunks.keys():
		if abs(coord.x - pc.x) > VIEW_RADIUS + 1 or abs(coord.y - pc.y) > VIEW_RADIUS + 1:
			to_remove.append(coord)
	for coord in to_remove:
		var node: Node3D = _loaded_chunks[coord]
		if is_instance_valid(node):
			node.queue_free()
		_loaded_chunks.erase(coord)

	# Yeni görünür chunk'ları sıraya al
	_pending_chunks.clear()
	for dx in range(-VIEW_RADIUS, VIEW_RADIUS + 1):
		for dz in range(-VIEW_RADIUS, VIEW_RADIUS + 1):
			var c := Vector2i(pc.x + dx, pc.y + dz)
			if not _loaded_chunks.has(c):
				if immediate:
					_create_chunk(c)
				else:
					_pending_chunks.append(c)


func _create_chunk(coord: Vector2i) -> void:
	var chunk_node := Node3D.new()
	chunk_node.name = "Chunk_%d_%d" % [coord.x, coord.y]
	var origin_x := float(coord.x) * CHUNK_SIZE
	var origin_z := float(coord.y) * CHUNK_SIZE
	chunk_node.position = Vector3(origin_x, 0.0, origin_z)
	world_props.add_child(chunk_node)
	_loaded_chunks[coord] = chunk_node

	# Sürekli yükseklik haritalı arazi mesh'i (komşu chunk'larla sıfır boşluk!)
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var step := CHUNK_SIZE / float(CHUNK_SUBDIVS)

	for iz in CHUNK_SUBDIVS:
		for ix in CHUNK_SUBDIVS:
			var lx0 := float(ix) * step
			var lz0 := float(iz) * step
			var lx1 := lx0 + step
			var lz1 := lz0 + step

			var p00 := Vector3(lx0, get_terrain_height(origin_x + lx0, origin_z + lz0), lz0)
			var p10 := Vector3(lx1, get_terrain_height(origin_x + lx1, origin_z + lz0), lz0)
			var p01 := Vector3(lx0, get_terrain_height(origin_x + lx0, origin_z + lz1), lz1)
			var p11 := Vector3(lx1, get_terrain_height(origin_x + lx1, origin_z + lz1), lz1)

			st.set_uv(Vector2(0, 0)); st.add_vertex(p00)
			st.set_uv(Vector2(1, 0)); st.add_vertex(p10)
			st.set_uv(Vector2(1, 1)); st.add_vertex(p11)

			st.set_uv(Vector2(0, 0)); st.add_vertex(p00)
			st.set_uv(Vector2(1, 1)); st.add_vertex(p11)
			st.set_uv(Vector2(0, 1)); st.add_vertex(p01)

	st.generate_normals()
	var arr_mesh := st.commit()
	var mesh_inst := MeshInstance3D.new()
	mesh_inst.mesh = arr_mesh
	mesh_inst.material_override = _mat_grass
	chunk_node.add_child(mesh_inst)
	mesh_inst.create_trimesh_collision()

	# Deterministik prosedürel orman, kayalar ve kristaller
	_populate_chunk_props(chunk_node, coord, origin_x, origin_z)


func _populate_chunk_props(chunk_node: Node3D, coord: Vector2i, origin_x: float, origin_z: float) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = hash(coord)

	# Hafif PBR ağaçlar (3-5 adet/chunk — köy, kale ve portalların dışında)
	var placed_positions: Array[Vector2] = []
	var tree_count := rng.randi_range(3, 5)
	for _i in tree_count:
		var lx := rng.randf_range(3.0, CHUNK_SIZE - 3.0)
		var lz := rng.randf_range(3.0, CHUNK_SIZE - 3.0)
		var wx := origin_x + lx
		var wz := origin_z + lz
		if Vector2(wx, wz).length() < 58.0:
			continue
		if _is_too_close(Vector2(lx, lz), placed_positions, 5.5):
			continue
		placed_positions.append(Vector2(lx, lz))
		var wy := get_terrain_height(wx, wz)
		_spawn_lightweight_tree(chunk_node, Vector3(lx, wy - 0.15, lz), rng.randf_range(1.25, 1.85))

	# Kayalar (1-2 adet/chunk — doğal kaya boyutu ve çarpışma aktif)
	var rock_count := rng.randi_range(1, 2)
	for _j in rock_count:
		var lx := rng.randf_range(3.0, CHUNK_SIZE - 3.0)
		var lz := rng.randf_range(3.0, CHUNK_SIZE - 3.0)
		var wx := origin_x + lx
		var wz := origin_z + lz
		if Vector2(wx, wz).length() < 58.0:
			continue
		if _is_too_close(Vector2(lx, lz), placed_positions, 4.5):
			continue
		placed_positions.append(Vector2(lx, lz))
		var wy := get_terrain_height(wx, wz)
		_spawn_gltf(SCENE_BOULDER, Vector3(lx, wy - 0.15, lz), rng.randf_range(0.55, 1.15), rng.randf_range(0.0, 360.0), chunk_node, true)

	# Toplanabilir Ay Kristalleri (%45 şans/chunk — 40 sn keşif döngüsü)
	if rng.randf() < 0.45:
		var lx := rng.randf_range(6.0, CHUNK_SIZE - 6.0)
		var lz := rng.randf_range(6.0, CHUNK_SIZE - 6.0)
		var wx := origin_x + lx
		var wz := origin_z + lz
		if Vector2(wx, wz).length() >= VILLAGE_FLAT_RADIUS and not _is_too_close(Vector2(lx, lz), placed_positions, 4.0):
			placed_positions.append(Vector2(lx, lz))
			var wy := get_terrain_height(wx, wz)
			var col_node := CollectibleNode.new()
			col_node.position = Vector3(lx, wy, lz)
			chunk_node.add_child(col_node)
			var c_mesh := _add_box(col_node, Vector3(0, 1.25, 0), Vector3(0.55, 1.5, 0.55), _mat_crystal, false, Vector3(0, 30, 0))
			col_node.setup(CollectibleNode.RewardType.MOON_CRYSTAL, c_mesh)

	# Açılabilir Hazine Sandığı (%22 şans/chunk)
	if rng.randf() < 0.22:
		var lx := rng.randf_range(6.0, CHUNK_SIZE - 6.0)
		var lz := rng.randf_range(6.0, CHUNK_SIZE - 6.0)
		var wx := origin_x + lx
		var wz := origin_z + lz
		if Vector2(wx, wz).length() >= VILLAGE_FLAT_RADIUS and not _is_too_close(Vector2(lx, lz), placed_positions, 4.0):
			placed_positions.append(Vector2(lx, lz))
			var wy := get_terrain_height(wx, wz)
			var chest_node := CollectibleNode.new()
			chest_node.position = Vector3(lx, wy, lz)
			chunk_node.add_child(chest_node)
			var chest_vis := _spawn_gltf(SCENE_CHEST, Vector3.ZERO, 1.0, rng.randf_range(0.0, 360.0), chest_node, false)
			chest_node.setup(CollectibleNode.RewardType.TREASURE_CHEST, chest_vis)

	# Hafif Eğrelti Otları (LOD: 55m sonrası çizilmez) ve Ağaç Kütükleri (çarpışmalı)
	var tuft_count := rng.randi_range(2, 4)
	for _k in tuft_count:
		var lx := rng.randf_range(1.5, CHUNK_SIZE - 1.5)
		var lz := rng.randf_range(1.5, CHUNK_SIZE - 1.5)
		var wx := origin_x + lx
		var wz := origin_z + lz
		if Vector2(wx, wz).length() < 56.0:
			continue
		var wy := get_terrain_height(wx, wz)
		var fern := _spawn_gltf(SCENE_FERN, Vector3(lx, wy - 0.05, lz), rng.randf_range(1.1, 1.6), rng.randf_range(0.0, 360.0), chunk_node, false)
		_apply_lod_distance(fern, 55.0)

	if rng.randf() < 0.3:
		var lx := rng.randf_range(5.0, CHUNK_SIZE - 5.0)
		var lz := rng.randf_range(5.0, CHUNK_SIZE - 5.0)
		var wx := origin_x + lx
		var wz := origin_z + lz
		if Vector2(wx, wz).length() >= 58.0 and not _is_too_close(Vector2(lx, lz), placed_positions, 3.5):
			var wy := get_terrain_height(wx, wz)
			_spawn_gltf(SCENE_STUMP, Vector3(lx, wy - 0.1, lz), rng.randf_range(0.9, 1.25), rng.randf_range(0.0, 360.0), chunk_node, true)

	# Albion Tarzı Maden Damarı (%30) ve Kadim Odun (%30) toplama noktaları
	if rng.randf() < 0.30:
		var lx := rng.randf_range(6.0, CHUNK_SIZE - 6.0)
		var lz := rng.randf_range(6.0, CHUNK_SIZE - 6.0)
		var wx := origin_x + lx
		var wz := origin_z + lz
		if Vector2(wx, wz).length() >= 58.0 and not _is_too_close(Vector2(lx, lz), placed_positions, 4.0):
			placed_positions.append(Vector2(lx, lz))
			var wy := get_terrain_height(wx, wz)
			var ore_node := CollectibleNode.new()
			ore_node.position = Vector3(lx, wy, lz)
			chunk_node.add_child(ore_node)
			var ore_vis := _add_box(ore_node, Vector3(0, 0.45, 0), Vector3(1.1, 0.9, 1.1), _mat_stone_dark, false, Vector3(12, 25, 0))
			ore_node.setup(CollectibleNode.RewardType.ORE_VEIN, ore_vis)

	if rng.randf() < 0.30:
		var lx := rng.randf_range(6.0, CHUNK_SIZE - 6.0)
		var lz := rng.randf_range(6.0, CHUNK_SIZE - 6.0)
		var wx := origin_x + lx
		var wz := origin_z + lz
		if Vector2(wx, wz).length() >= 58.0 and not _is_too_close(Vector2(lx, lz), placed_positions, 4.0):
			placed_positions.append(Vector2(lx, lz))
			var wy := get_terrain_height(wx, wz)
			var wood_node := CollectibleNode.new()
			wood_node.position = Vector3(lx, wy, lz)
			chunk_node.add_child(wood_node)
			var wood_vis := _add_cylinder(wood_node, Vector3(0, 0.35, 0), 0.32, 0.36, 1.6, _mat_bark, false)
			wood_vis.rotation_degrees.z = 90.0
			wood_node.setup(CollectibleNode.RewardType.WOOD_LOG, wood_vis)

	# Açık dünyada devriye gezen canavarlar (Rün Golemi, Kristal Elemental, Karanlık Yağmacı)
	if rng.randf() < 0.60:
		var lx := rng.randf_range(8.0, CHUNK_SIZE - 8.0)
		var lz := rng.randf_range(8.0, CHUNK_SIZE - 8.0)
		var wx := origin_x + lx
		var wz := origin_z + lz
		if Vector2(wx, wz).length() >= 62.0:
			var wy := get_terrain_height(wx, wz)
			var enemy := WildEnemy.new()
			enemy.position = Vector3(lx, wy + 0.2, lz)
			chunk_node.add_child(enemy)
			var dist := Vector2(wx, wz).length()
			var lvl := clampi(1 + int((dist - VILLAGE_FLAT_RADIUS) / 40.0), 1, 15)
			var roll := rng.randf()
			if roll < 0.25:
				enemy.setup("Rün Golemi [Elit]", 520, WildEnemy.MonsterKind.RUNE_GOLEM, lvl)
			elif roll < 0.60:
				enemy.setup("Kristal Elemental", 300, WildEnemy.MonsterKind.CRYSTAL_ELEMENTAL, lvl)
			else:
				enemy.setup("Karanlık Yağmacı", 260, WildEnemy.MonsterKind.DARK_RAIDER, lvl)

	# Gökyüzünde süzülen yaban kuşları (%45 şans/chunk)
	if rng.randf() < 0.45:
		var lx := rng.randf_range(8.0, CHUNK_SIZE - 8.0)
		var lz := rng.randf_range(8.0, CHUNK_SIZE - 8.0)
		var wx := origin_x + lx
		var wz := origin_z + lz
		var wy := get_terrain_height(wx, wz)
		var bird := WildAnimal.new()
		bird.position = Vector3(lx, wy + rng.randf_range(9.0, 14.0), lz)
		chunk_node.add_child(bird)
		var bird_mdl := "res://assets/characters/Stork.glb" if rng.randf() < 0.7 else "res://assets/characters/Parrot.glb"
		bird.setup(true, bird_mdl, rng.randf_range(7.0, 13.0))

	# Dış bölge yolcu kampları (%18 şans/chunk)
	if rng.randf() < 0.18:
		var lx := rng.randf_range(10.0, CHUNK_SIZE - 10.0)
		var lz := rng.randf_range(10.0, CHUNK_SIZE - 10.0)
		var wx := origin_x + lx
		var wz := origin_z + lz
		if Vector2(wx, wz).length() >= VILLAGE_FLAT_RADIUS + 14.0 and not _is_too_close(Vector2(lx, lz), placed_positions, 5.0):
			var wy := get_terrain_height(wx, wz)
			_spawn_gltf(SCENE_FIRE_PIT, Vector3(lx, wy, lz), 1.0, 0.0, chunk_node, true)
			_spawn_gltf(SCENE_CHAIR, Vector3(lx + 1.8, wy, lz + 0.5), 1.0, -70.0, chunk_node, true)
			_spawn_gltf(SCENE_BARREL, Vector3(lx - 1.6, wy, lz - 0.8), 1.0, 20.0, chunk_node, true)


func _apply_lod_distance(node: Node, max_dist: float) -> void:
	if node == null:
		return
	if node is GeometryInstance3D:
		(node as GeometryInstance3D).visibility_range_end = max_dist
	for child in node.get_children():
		_apply_lod_distance(child, max_dist)


func _update_day_night_cycle(delta: float) -> void:
	_day_time = fmod(_day_time + delta / 240.0, 1.0)
	if sun_light == null or world_env == null or world_env.environment == null:
		return
	var env := world_env.environment
	var sun_angle := _day_time * TAU
	var sun_height := sin(sun_angle)
	var day_t := clampf((sun_height + 0.15) / 1.15, 0.0, 1.0)
	var sunset_t := clampf(1.0 - absf(sun_height) * 3.5, 0.0, 1.0)

	sun_light.rotation_degrees = Vector3(-clampf(sun_height * 55.0, 18.0, 62.0), 38.0, 0.0)
	sun_light.light_energy = lerpf(0.42, 1.55, day_t)
	env.ambient_light_energy = lerpf(0.45, 0.95, day_t)

	var day_sun := Color(1.0, 0.96, 0.88)
	var night_sun := Color(0.48, 0.60, 0.90)
	var sunset_sun := Color(1.0, 0.68, 0.42)
	sun_light.light_color = night_sun.lerp(day_sun, day_t).lerp(sunset_sun, sunset_t * 0.75)

	var day_fog := Color(0.58, 0.76, 0.96)
	var night_fog := Color(0.14, 0.19, 0.34)
	var sunset_fog := Color(0.84, 0.58, 0.48)
	env.fog_light_color = night_fog.lerp(day_fog, day_t).lerp(sunset_fog, sunset_t * 0.7)

	if env.sky and env.sky.sky_material is ProceduralSkyMaterial:
		var sky_mat := env.sky.sky_material as ProceduralSkyMaterial
		var day_top := Color(0.22, 0.52, 0.92)
		var night_top := Color(0.05, 0.08, 0.18)
		sky_mat.sky_top_color = night_top.lerp(day_top, day_t)
		sky_mat.sky_horizon_color = env.fog_light_color
		sky_mat.ground_horizon_color = env.fog_light_color * 0.85


func _build_aura_citadel_landmark() -> void:
	# Uzaktan görünen dev Başkent Aura Kalesi kulesi (Landmark)
	var citadel := Node3D.new()
	citadel.position = Vector3(0, 0, -48)
	world_props.add_child(citadel)

	# Kale kemer kapısı (ortasından yürünebilir)
	_add_box(citadel, Vector3(-4.2, 3.0, 0), Vector3(4.0, 6.0, 3.0), _mat_stone_dark, true)
	_add_box(citadel, Vector3(4.2, 3.0, 0), Vector3(4.0, 6.0, 3.0), _mat_stone_dark, true)
	_add_box(citadel, Vector3(0, 5.2, 0), Vector3(12.4, 2.0, 3.2), _mat_stone, true)

	# 26 metrelik ana gözetleme kulesi ve parlayan rün feneri
	_add_cylinder(citadel, Vector3(0, 13.0, -5.5), 3.2, 4.4, 26.0, _mat_stone_dark, true)
	_add_cylinder(citadel, Vector3(0, 26.8, -5.5), 0.0, 4.2, 4.5, _mat_roof, false)
	_add_box(citadel, Vector3(0, 29.8, -5.5), Vector3(1.2, 2.6, 1.2), _mat_crystal, false, Vector3(0, 45, 0))

	# Yan burçlar
	for sx in [-7.5, 7.5]:
		_add_cylinder(citadel, Vector3(sx, 7.5, -2.5), 1.8, 2.2, 15.0, _mat_stone, true)
		_add_cylinder(citadel, Vector3(sx, 15.8, -2.5), 0.0, 2.4, 3.0, _mat_roof, false)


func _spawn_sky_seal_shrine() -> void:
	var shrine := Node3D.new()
	shrine.position = Vector3(0, 0.2, -43.5)
	world_props.add_child(shrine)

	_add_cylinder(shrine, Vector3(0, 0.35, 0), 2.4, 2.8, 0.7, _mat_stone_dark, true)
	var crystal := _add_box(shrine, Vector3(0, 2.2, 0), Vector3(0.95, 2.2, 0.95), _mat_crystal, false, Vector3(18, 45, 18))
	var lbl := Label3D.new()
	lbl.text = "GÖKYÜZÜ MÜHRÜ KRİSTALİ\n[Bölüm 5]"
	lbl.position = Vector3(0, 4.1, 0)
	lbl.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	lbl.font_size = 38
	lbl.outline_size = 6
	lbl.modulate = Color(0.38, 0.88, 1.0)
	shrine.add_child(lbl)

	var area := Area3D.new()
	var col := CollisionShape3D.new()
	var sph := SphereShape3D.new()
	sph.radius = 3.2
	col.shape = sph
	area.add_child(col)
	shrine.add_child(area)
	area.body_entered.connect(func(body: Node3D):
		if not (body is PlayerController):
			return
		if GameState.complete_quest_chapter(5):
			SkillVFX.spawn_shockwave_ring(self, shrine.global_position + Vector3(0, 0.4, 0), 6.0, Color(0.35, 0.88, 1.0))
			SkillVFX.spawn_skill_particles(self, crystal.global_position, "water_vortex", 48)
			NetworkManager.send_chat_message("Hikâye", "GÖKYÜZÜ MÜHRÜ KIRILDI! B+ Uçuş/Binek kilidi açıldı ve 'Gökyüzü Fatihi' unvanı kazanıldı!")
		else:
			var q := GameState.get_current_active_quest()
			if q and q.chapter < 5:
				NetworkManager.send_chat_message("Hikâye", "Gökyüzü Mührü henüz uyanmadı. Önce %s görevini tamamla." % q.title)
	)


func _is_too_close(pos: Vector2, existing: Array[Vector2], min_dist: float) -> bool:
	for p in existing:
		if p.distance_to(pos) < min_dist:
			return true
	return false


func _spawn_lightweight_tree(parent: Node3D, pos: Vector3, sc: float) -> void:
	var tree := Node3D.new()
	tree.position = pos
	tree.scale = Vector3.ONE * sc
	parent.add_child(tree)

	_add_cylinder(tree, Vector3(0, 2.4, 0), 0.22, 0.44, 4.8, _mat_bark, true)
	# Organik yaprak kümeleri (konik piramit yerine doğal dal & yaprak formu)
	var clusters := [
		[Vector3(0, 5.2, 0), 2.1],
		[Vector3(-1.1, 4.6, 0.7), 1.5],
		[Vector3(1.1, 4.7, -0.6), 1.55],
		[Vector3(0.4, 4.5, 1.0), 1.35],
		[Vector3(-0.3, 6.2, -0.2), 1.4]
	]
	for cl in clusters:
		var s := SphereMesh.new()
		s.radius = cl[1]
		s.height = cl[1] * 1.55
		s.radial_segments = 10
		s.rings = 6
		_add_mesh(tree, cl[0], s, _mat_foliage)


func _init_materials() -> void:
	_mat_grass = _load_polyhaven_pbr("grass", 0.35, 1.0, Color(0.95, 1.0, 0.92))
	_mat_dirt = _load_polyhaven_pbr("dirt", 0.40, 1.1, Color(0.95, 0.92, 0.88))
	_mat_stone = _load_polyhaven_pbr("stone", 0.45, 1.2, Color(0.96, 0.96, 0.98))
	_mat_stone_dark = _load_polyhaven_pbr("stone", 0.38, 1.2, Color(0.65, 0.67, 0.72))
	_mat_wood = _load_polyhaven_pbr("wood", 0.50, 1.0, Color(0.95, 0.88, 0.80))
	_mat_wall = _load_polyhaven_pbr("wall", 0.45, 0.8, Color(0.98, 0.96, 0.92))
	_mat_roof = _load_polyhaven_pbr("roof", 0.45, 1.1, Color(0.98, 0.90, 0.86))
	_mat_bark = _load_polyhaven_pbr("bark", 0.55, 1.2, Color(0.95, 0.90, 0.85))
	_mat_foliage = _load_polyhaven_pbr("grass", 0.65, 0.8, Color(0.28, 0.56, 0.24))

	_mat_water = _make_mat(Color(0.10, 0.44, 0.74, 0.84), 0.05)
	_mat_water.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	_mat_water.metallic = 0.35

	_mat_crystal = _make_mat(Color(0.35, 0.85, 1.0), 0.15, Color(0.25, 0.75, 1.0), 2.4)
	_mat_forge = _make_mat(Color(1.0, 0.42, 0.12), 0.35, Color(1.0, 0.35, 0.08), 2.8)
	_mat_window = _make_mat(Color(1.0, 0.88, 0.55), 0.18, Color(1.0, 0.80, 0.40), 1.6)
	_mat_foliage = _load_polyhaven_pbr("grass", 0.6, 0.8, Color(0.25, 0.55, 0.25))


func _load_polyhaven_pbr(folder: String, triplanar_scale: float, normal_scale: float, tint: Color) -> StandardMaterial3D:
	var base := "res://assets/textures/%s" % folder
	var m := StandardMaterial3D.new()
	m.albedo_color = tint

	var diff_path := "%s/Diffuse.jpg" % base
	if ResourceLoader.exists(diff_path):
		m.albedo_texture = load(diff_path)

	var nor_path := "%s/nor_gl.jpg" % base
	if ResourceLoader.exists(nor_path):
		m.normal_enabled = true
		m.normal_texture = load(nor_path)
		m.normal_scale = normal_scale

	var rough_path := "%s/Rough.jpg" % base
	if ResourceLoader.exists(rough_path):
		m.roughness_texture = load(rough_path)

	m.uv1_triplanar = true
	m.uv1_scale = Vector3(triplanar_scale, triplanar_scale, triplanar_scale)
	return m


func _make_mat(albedo: Color, roughness: float, emission: Color = Color.BLACK, emission_energy: float = 0.0) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = albedo
	m.roughness = roughness
	if emission_energy > 0.0:
		m.emission_enabled = true
		m.emission = emission
		m.emission_energy_multiplier = emission_energy
	return m


func _spawn_gltf(scene: PackedScene, pos: Vector3, scale_val: float = 1.0, rot_y_deg: float = 0.0, parent: Node3D = null, with_collision: bool = true) -> Node3D:
	if scene == null:
		return null
	var inst := scene.instantiate() as Node3D
	if inst == null:
		return null
	inst.position = pos
	inst.scale = Vector3.ONE * scale_val
	inst.rotation_degrees.y = rot_y_deg
	(parent if parent else world_props).add_child(inst)
	if with_collision:
		_apply_gltf_collision(inst)
	return inst


func _apply_gltf_collision(node: Node) -> void:
	if node is MeshInstance3D:
		var mi := node as MeshInstance3D
		if mi.mesh:
			mi.create_convex_collision()
	for child in node.get_children():
		_apply_gltf_collision(child)


func _add_mesh(parent: Node3D, pos: Vector3, mesh: Mesh, mat: Material, col_shape: Shape3D = null, rot_deg: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = mat

	if col_shape != null:
		var body := StaticBody3D.new()
		body.position = pos
		body.rotation_degrees = rot_deg
		var col := CollisionShape3D.new()
		col.shape = col_shape
		body.add_child(col)
		body.add_child(mi)
		parent.add_child(body)
	else:
		mi.position = pos
		mi.rotation_degrees = rot_deg
		parent.add_child(mi)
	return mi


func _add_box(parent: Node3D, pos: Vector3, size: Vector3, mat: Material, with_collision: bool = true, rot_deg: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var box := BoxMesh.new()
	box.size = size
	var shape: BoxShape3D = null
	if with_collision:
		shape = BoxShape3D.new()
		shape.size = size
	return _add_mesh(parent, pos, box, mat, shape, rot_deg)


func _add_cylinder(parent: Node3D, pos: Vector3, top_r: float, bot_r: float, h: float, mat: Material, with_collision: bool = false) -> MeshInstance3D:
	var cyl := CylinderMesh.new()
	cyl.top_radius = top_r
	cyl.bottom_radius = bot_r
	cyl.height = h
	cyl.radial_segments = 18
	var shape: CylinderShape3D = null
	if with_collision:
		shape = CylinderShape3D.new()
		shape.radius = max(top_r, bot_r)
		shape.height = h
	return _add_mesh(parent, pos, cyl, mat, shape)


func _build_village_center() -> void:
	# Merkez taş meydan ve ana yollar
	_add_cylinder(world_props, Vector3(0, 0.02, 0), 12.5, 13.0, 0.04, _mat_dirt, false)
	_add_cylinder(world_props, Vector3(0, 0.045, 0), 11.2, 11.5, 0.05, _mat_stone, false)

	_build_road_segment(Vector3(0, 0, -24), Vector3(4.6, 0.05, 36))
	_build_road_segment(Vector3(0, 0, 22), Vector3(4.6, 0.05, 30))
	_build_road_segment(Vector3(-24, 0, 0), Vector3(36, 0.05, 4.4))
	_build_road_segment(Vector3(24, 0, 0), Vector3(36, 0.05, 4.4))

	# Yol bitişlerine yuvarlak taş meydan/dönemeç (keskin dikdörtgen bitişi yumuşatır)
	for end_pos in [Vector3(0, 0, -42), Vector3(0, 0, 37), Vector3(-42, 0, 0), Vector3(42, 0, 0)]:
		_add_cylinder(world_props, end_pos + Vector3(0, 0.02, 0), 4.2, 4.6, 0.04, _mat_dirt, false)
		_add_cylinder(world_props, end_pos + Vector3(0, 0.04, 0), 3.3, 3.6, 0.05, _mat_stone, false)

	for lp in [Vector3(-4.0, 0, -10), Vector3(4.0, 0, -10), Vector3(-4.0, 0, 10), Vector3(4.0, 0, 10)]:
		_spawn_street_lamp(lp)

	# Aura Gölü & ahşap iskele + kamp alanı
	_add_cylinder(world_props, Vector3(-30, 0.01, 24), 13.5, 14.5, 0.06, _mat_dirt, false)
	_add_cylinder(world_props, Vector3(-30, 0.045, 24), 12.2, 12.6, 0.05, _mat_water, false)
	_add_box(world_props, Vector3(-18, 0.25, 24), Vector3(7.5, 0.2, 2.4), _mat_wood, true)
	_spawn_gltf(SCENE_BARREL, Vector3(-15.0, 0.35, 23.2), 1.0, 15.0)
	_spawn_gltf(SCENE_CRATE, Vector3(-15.2, 0.25, 24.8), 1.0, 25.0)

	# Meydan Kamp Ateşi & Hazine Sandığı
	_spawn_gltf(SCENE_FIRE_PIT, Vector3(6.5, 0.06, 6.5), 1.2, 0.0)
	var camp_light := OmniLight3D.new()
	camp_light.position = Vector3(6.5, 0.9, 6.5)
	camp_light.light_color = Color(1.0, 0.52, 0.18)
	camp_light.omni_range = 10.0
	camp_light.light_energy = 2.0
	world_props.add_child(camp_light)
	_spawn_gltf(SCENE_CHEST, Vector3(-7.5, 0.06, 6.5), 1.0, 35.0)
	_spawn_gltf(SCENE_CRATE, Vector3(-9.0, 0.06, 5.4), 1.0, 10.0)

	# Girilebilir ve birbirinden farklı 7 Köy/Dış Bölge Binası + Zindan Portalları + Senaryo NPC'leri
	_build_enterable_house(Vector3(-14, 0, -16), "Demirci", true)
	_build_enterable_house(Vector3(14, 0, -16), "Simyacı", false)
	_build_enterable_house(Vector3(22, 0, 12), "Köy Evi", false)
	_build_enterable_house(Vector3(14, 0, 24), "Han", false)
	_build_enterable_house(Vector3(-16, 0, -32), "Nöbetçi", false)
	_build_enterable_house(Vector3(-28, 0, -12), "Köy Evi", false)
	_build_enterable_house(Vector3(34, 0, -10), "Nöbetçi", false)
	_spawn_dungeon_portals()
	_spawn_scenario_npcs()


func _spawn_dungeon_portals() -> void:
	var portals := [
		{"name": "Fısıltı Mağarası (Zindan)", "pos": Vector3(22, 0, -38), "rot": -25.0},
		{"name": "Antik Golem Tapınağı (Zindan)", "pos": Vector3(-34, 0, -30), "rot": 35.0}
	]
	for pt in portals:
		var portal := DungeonPortal.new()
		portal.position = pt["pos"]
		portal.rotation_degrees.y = pt["rot"]
		world_props.add_child(portal)
		portal.setup(pt["name"])


func _spawn_scenario_npcs() -> void:
	var npcs := [
		{
			"name": "Demirci Usta",
			"role": "Bölüm 1 • Kül ve Örs",
			"line": "Hoş geldin Aura Muhafızı! İlk destek kılıcın ve yoldaş uyum tılsımın örste hazır.",
			"model": "res://assets/models/kaykit/characters/Barbarian.glb",
			"pos": Vector3(-12.5, 0.2, -16.5),
			"ch": 1,
			"rot": 25.0,
			"cd": {
				2: "Silahın hazır! Şimdi Zindan Rehberi Lyra'nın gösterdiği Fısıltı Mağarası'na git.",
				999: "Kıtanın en güçlü silahları senin elinde, Aura Efsanesi!"
			}
		},
		{
			"name": "Simyacı Elara",
			"role": "Bölüm 3 • Ay Kristali",
			"line": "Rün vadilerinden 10 Ay Kristali toplayıp [C] Zanaat tezgahında Büyüme İksiri üret.",
			"model": "res://assets/models/kaykit/characters/Mage.glb",
			"pos": Vector3(14.0, 0.2, -16.0),
			"ch": 0,
			"rot": -20.0,
			"cd": {
				1: "Önce Demirci Usta'dan ilk ekipmanını al, sonra simya tariflerimi paylaşacağım.",
				3: "Bölüm 3 zamanı! Rün vadilerinden 10 Ay Kristali topla ve [C] Zanaat ekranında Büyüme İksiri damıt!",
				999: "İksirlerin Aura Yumurtası ile mükemmel uyum içinde!"
			}
		},
		{
			"name": "Tüccar Kaan",
			"role": "Dünya Pazarı",
			"line": "Meydanımız canlıdır! Zindan ganimetlerini Dünya Pazarı'nda Altın veya Elmas'a satabilirsin.",
			"model": "res://assets/characters/RPM_Human.glb",
			"pos": Vector3(-5.0, 0.05, 3.0),
			"ch": 0,
			"rot": 45.0,
			"cd": {
				999: "Aura Efsanesi meydanımızda! Pazar her zaman emrinde."
			}
		},
		{
			"name": "Zindan Rehberi Lyra",
			"role": "Bölüm 2 • Fısıltı Mağarası",
			"line": "Yoldaşınla güçlenince üst menüden Zindan: Stone Golem'e girip kadim bossu temizle!",
			"model": "res://assets/models/kaykit/characters/Rogue_Hooded.glb",
			"pos": Vector3(4.5, 0.05, -14.0),
			"ch": 0,
			"rot": -30.0,
			"cd": {
				2: "Fısıltı Mağarası'ndaki Kadim Taş Golem kule kristallerini karartıyor. Portaldan veya üst menüden Zindan'a gir!",
				3: "Golem'i devirdin! Şimdi Simyacı Elara ile Ay Kristali simyasına geç.",
				999: "Fısıltı Mağarası artık özgür, harika iş!"
			}
		},
		{
			"name": "Nöbetçi Kaptan",
			"role": "Bölüm 5 • Kuzey Sınırı",
			"line": "İlerideki Fısıltı Ormanı ve Rün Vadisi sonsuzdur. Dikkatli keşfet!",
			"model": "res://assets/models/kaykit/characters/Knight.glb",
			"pos": Vector3(-14.5, 0.2, -27.5),
			"ch": 0,
			"rot": 15.0,
			"cd": {
				5: "Dört element hizalandı! Kuzey kulemizin önündeki Gökyüzü Mührü Kristali'ne dokun ve mührü kır!",
				6: "Gökyüzü açık! Şimdi kuzey sınırındaki bir [Elit] Rün Golemi yenerek Aura Efsanesi ol!",
				999: "Surlarımız senin sayende güvende, Komutan!"
			}
		},
		{
			"name": "Arşivci Orin",
			"role": "Aura Kroniği [J]",
			"line": "Tüm kıtanın hikâyesini ve aktif bölümünü görmek için [J] tuşuna bas!",
			"model": "res://assets/models/kaykit/characters/Mage.glb",
			"pos": Vector3(6.5, 0.05, 2.5),
			"ch": 0,
			"rot": -35.0,
			"cd": {
				4: "Aura Yumurtan rezonansa girdi! Üst menüden Çağrı Sunağı'nı aç ve kaderindeki sınıfı uyandır!",
				6: "Son sınav: Kuzeydeki bir [Elit] Rün Golemi yenerek Aura Efsanesi unvanını kazan!",
				999: "Adın Aura Kroniği'ne altın harflerle yazıldı!"
			}
		}
	]
	for n in npcs:
		var npc := NPCVillager.new()
		npc.position = n["pos"]
		world_props.add_child(npc)
		npc.setup(n["name"], n["role"], n["line"], n["model"], n["ch"], n["rot"], n.get("cd", {}))


func _build_road_segment(pos: Vector3, size: Vector3) -> void:
	_add_box(world_props, pos + Vector3(0, 0.015, 0), size + Vector3(1.2, 0, 1.2), _mat_dirt, false)
	_add_box(world_props, pos + Vector3(0, 0.04, 0), size, _mat_stone, false)


func _spawn_street_lamp(pos: Vector3) -> void:
	_add_cylinder(world_props, pos + Vector3(0, 1.7, 0), 0.09, 0.13, 3.4, _mat_wood, true)
	_spawn_gltf(SCENE_LANTERN, pos + Vector3(0, 3.4, 0), 1.4, 0.0)
	var light := OmniLight3D.new()
	light.position = pos + Vector3(0, 3.4, 0)
	light.light_color = Color(1.0, 0.82, 0.50)
	light.omni_range = 11.0
	light.light_energy = 1.6
	world_props.add_child(light)


func _build_enterable_house(origin: Vector3, role_type: String, is_blacksmith: bool) -> void:
	var house := Node3D.new()
	house.position = origin
	world_props.add_child(house)

	var w := 8.4
	var d := 7.0
	var h := 3.2
	var thick := 0.36

	_add_box(house, Vector3(0, 0.06, 0), Vector3(w + 0.5, 0.12, d + 0.5), _mat_stone_dark, true)
	_add_box(house, Vector3(0, 0.14, 0), Vector3(w, 0.12, d), _mat_wood, true)
	_add_box(house, Vector3(0, h * 0.5, -d * 0.5), Vector3(w, h, thick), _mat_wall, true)
	_add_box(house, Vector3(-w * 0.5, h * 0.5, 0), Vector3(thick, h, d), _mat_wall, true)
	_add_box(house, Vector3(w * 0.5, h * 0.5, 0), Vector3(thick, h, d), _mat_wall, true)

	_add_box(house, Vector3(-w * 0.5 - 0.05, 1.7, 0), Vector3(0.12, 1.0, 1.2), _mat_window, false)
	_add_box(house, Vector3(w * 0.5 + 0.05, 1.7, 0), Vector3(0.12, 1.0, 1.2), _mat_window, false)
	# Ortaçağ ahşap köşe direkleri
	for cx in [-w * 0.5, w * 0.5]:
		for cz in [-d * 0.5, d * 0.5]:
			_add_box(house, Vector3(cx, h * 0.5, cz), Vector3(0.42, h + 0.1, 0.42), _mat_wood, false)

	var side_w := (w - 1.4) * 0.5
	var door_h := 2.2
	_add_box(house, Vector3(-w * 0.5 + side_w * 0.5, h * 0.5, d * 0.5), Vector3(side_w, h, thick), _mat_wall, true)
	_add_box(house, Vector3(w * 0.5 - side_w * 0.5, h * 0.5, d * 0.5), Vector3(side_w, h, thick), _mat_wall, true)
	# Normal insan kapısı (1.4m x 2.2m) ve ahşap kapı çerçevesi
	_add_box(house, Vector3(0, door_h + (h - door_h) * 0.5, d * 0.5), Vector3(1.4, h - door_h, thick), _mat_wall, true)
	_add_box(house, Vector3(-0.75, door_h * 0.5, d * 0.5), Vector3(0.16, door_h, thick + 0.08), _mat_wood, false)
	_add_box(house, Vector3(0.75, door_h * 0.5, d * 0.5), Vector3(0.16, door_h, thick + 0.08), _mat_wood, false)
	_add_box(house, Vector3(0, door_h + 0.08, d * 0.5), Vector3(1.66, 0.16, thick + 0.08), _mat_wood, false)

	# Oda içi düz ahşap tavan
	_add_box(house, Vector3(0, h - 0.08, 0), Vector3(w, 0.16, d), _mat_wood, true)

	var roof_mat := _mat_roof
	if role_type == "Simyacı":
		roof_mat = _mat_stone_dark
	elif role_type == "Nöbetçi":
		roof_mat = _mat_stone
	elif role_type == "Han":
		roof_mat = _mat_wood

	var roof_prism := PrismMesh.new()
	roof_prism.size = Vector3(w + 1.2, 2.2, d + 1.0)
	var roof_shape := BoxShape3D.new()
	roof_shape.size = Vector3(w + 1.0, 0.5, d + 0.8)
	_add_mesh(house, Vector3(0, h + 1.1, 0), roof_prism, roof_mat, roof_shape)
	_add_box(house, Vector3(w * 0.25, h + 1.6, -d * 0.2), Vector3(0.7, 1.4, 0.7), _mat_stone_dark, false)
	_spawn_gltf(SCENE_BARREL, Vector3(-w * 0.45, 0.12, d * 0.55), 1.0, 30.0, house)

	var light := OmniLight3D.new()
	light.position = Vector3(0, h - 0.6, 0)
	light.light_color = Color(0.55, 0.85, 1.0) if role_type == "Simyacı" else Color(1.0, 0.82, 0.55)
	light.omni_range = 9.0
	light.light_energy = 1.6
	house.add_child(light)

	if is_blacksmith:
		_add_box(house, Vector3(-2.6, 0.75, -2.2), Vector3(1.8, 1.4, 1.4), _mat_stone_dark, true)
		_add_box(house, Vector3(-2.6, 1.5, -2.2), Vector3(1.0, 0.3, 0.9), _mat_forge, false)
		_add_box(house, Vector3(0.4, 0.55, -1.2), Vector3(1.1, 0.85, 0.65), _mat_stone, true)
		_spawn_gltf(SCENE_TABLE, Vector3(2.6, 0.2, -2.2), 1.0, 0.0, house)
		_spawn_gltf(SCENE_CRATE, Vector3(3.1, 0.2, 0.4), 1.0, 20.0, house)
		_spawn_gltf(SCENE_SHIELD, Vector3(0.0, 2.0, -d * 0.5 + 0.28), 1.1, 0.0, house)

		var area := Area3D.new()
		area.position = Vector3(0.5, 1.0, -0.5)
		var col := CollisionShape3D.new()
		var sphere := SphereShape3D.new()
		sphere.radius = 2.4
		col.shape = sphere
		area.add_child(col)
		area.body_entered.connect(_on_blacksmith_entered)
		house.add_child(area)
	elif role_type == "Simyacı":
		_spawn_gltf(SCENE_TABLE, Vector3(0, 0.2, -1.4), 1.0, 0.0, house)
		_spawn_gltf(SCENE_BOOKSHELF, Vector3(-2.6, 0.2, -2.8), 1.0, 0.0, house)
		_spawn_gltf(SCENE_CHAIR, Vector3(0.4, 0.2, -0.4), 1.0, 180.0, house)
		_spawn_gltf(SCENE_FERN, Vector3(2.8, 0.2, -2.4), 1.3, 0.0, house, false)
		_add_box(house, Vector3(0, 1.35, -1.4), Vector3(0.4, 0.7, 0.4), _mat_crystal, false)
	elif role_type == "Han":
		_spawn_gltf(SCENE_FIRE_PIT, Vector3(-2.4, 0.2, -2.0), 1.0, 0.0, house)
		_spawn_gltf(SCENE_TABLE, Vector3(1.8, 0.2, -1.5), 1.0, 0.0, house)
		_spawn_gltf(SCENE_CHAIR, Vector3(1.8, 0.2, -0.4), 1.0, 180.0, house)
		_spawn_gltf(SCENE_CHAIR, Vector3(2.7, 0.2, -1.5), 1.0, -90.0, house)
		_spawn_gltf(SCENE_BARREL, Vector3(-3.2, 0.2, 1.6), 1.0, 10.0, house)
	elif role_type == "Nöbetçi":
		_spawn_gltf(SCENE_TABLE, Vector3(0.0, 0.2, -1.8), 1.0, 0.0, house)
		_spawn_gltf(SCENE_CHEST, Vector3(-2.8, 0.2, -2.2), 1.0, 15.0, house)
		_spawn_gltf(SCENE_CRATE, Vector3(2.8, 0.2, -2.0), 1.0, -10.0, house)
		_spawn_gltf(SCENE_SHIELD, Vector3(-1.4, 1.9, -d * 0.5 + 0.28), 1.1, 0.0, house)
		_spawn_gltf(SCENE_SHIELD, Vector3(1.4, 1.9, -d * 0.5 + 0.28), 1.1, 0.0, house)
	else:
		_spawn_gltf(SCENE_BED, Vector3(-2.0, 0.2, -1.6), 1.0, 0.0, house)
		_spawn_gltf(SCENE_TABLE, Vector3(1.6, 0.2, -1.2), 0.9, 0.0, house)
		_spawn_gltf(SCENE_CHAIR, Vector3(1.6, 0.2, -0.2), 1.0, 180.0, house)
		_spawn_gltf(SCENE_CHEST, Vector3(2.8, 0.2, -2.5), 0.9, -20.0, house)


func _on_blacksmith_entered(body: Node3D) -> void:
	if body is PlayerController:
		if GameState.complete_quest_chapter(1):
			NetworkManager.send_chat_message(
				"Sistem",
				"Bölüm 1 Tamamlandı! Demirci Usta'da ilk destek silahı ve yoldaş tılsımı dövüldü."
			)
