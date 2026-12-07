class_name CollectibleNode
extends Node3D
## Açık dünya keşif & toplama noktası: Ay Kristali, Hazine Sandığı, Maden Damarı ve Kadim Odun.

enum RewardType { MOON_CRYSTAL, TREASURE_CHEST, ORE_VEIN, WOOD_LOG }

var reward_type: RewardType = RewardType.MOON_CRYSTAL
var _collected: bool = false
var _time: float = 0.0
var _visual: Node3D


func setup(p_type: RewardType, visual_node: Node3D) -> void:
	add_to_group("collectibles")
	reward_type = p_type
	_visual = visual_node

	var area := Area3D.new()
	var col := CollisionShape3D.new()
	var sph := SphereShape3D.new()
	sph.radius = 2.1
	col.shape = sph
	area.add_child(col)
	area.body_entered.connect(_on_body_entered)
	add_child(area)


func _process(delta: float) -> void:
	if _collected or _visual == null:
		return
	if reward_type == RewardType.MOON_CRYSTAL:
		_time += delta
		_visual.rotation.y += delta * 1.4
		_visual.position.y = 1.25 + sin(_time * 2.5) * 0.18


func _on_body_entered(body: Node3D) -> void:
	if _collected or not (body is PlayerController):
		return
	_collected = true
	SoundFX.play_pickup()

	# Albion Bölge Çarpanı: Kırmızı Bölge (>= 140m) 2x kaynak verir
	var dist := Vector2(global_position.x, global_position.z).length()
	var mult := 2 if dist >= 140.0 else 1
	var zone_tag := " [Kırmızı Bölge 2x!]" if mult == 2 else ""

	match reward_type:
		RewardType.MOON_CRYSTAL:
			GameState.add_inventory_item("moon_crystal", "Ay Kristali", "Malzeme", 0, 1 * mult)
			SkillVFX.spawn_skill_particles(get_parent(), global_position + Vector3(0, 1.0, 0), "water_vortex", 24)
			NetworkManager.send_chat_message("Sistem", "+%d Ay Kristali toplandı!%s" % [1 * mult, zone_tag])
		RewardType.ORE_VEIN:
			GameState.add_inventory_item("star_steel", "Yıldız Çeliği", "Malzeme", 0, 1 * mult)
			SkillVFX.spawn_skill_particles(get_parent(), global_position + Vector3(0, 0.8, 0), "shield_wall", 22)
			NetworkManager.send_chat_message("Sistem", "Maden Damarı kazıldı: +%d Yıldız Çeliği!%s" % [1 * mult, zone_tag])
		RewardType.WOOD_LOG:
			GameState.add_inventory_item("ancient_wood", "Kadim Odun", "Malzeme", 0, 2 * mult)
			SkillVFX.spawn_skill_particles(get_parent(), global_position + Vector3(0, 0.8, 0), "flame_shield", 18)
			NetworkManager.send_chat_message("Sistem", "+%d Kadim Odun toplandı!%s" % [2 * mult, zone_tag])
		RewardType.TREASURE_CHEST:
			var gold_gain := 75 * mult
			GameState.gold += gold_gain
			GameState.currency_changed.emit(GameState.gold, GameState.diamonds, GameState.star_dust)
			GameState.add_inventory_item("star_steel", "Yıldız Çeliği", "Malzeme", 0, 1 * mult)
			SkillVFX.spawn_skill_particles(get_parent(), global_position + Vector3(0, 0.8, 0), "mark_target", 30)
			NetworkManager.send_chat_message("Sistem", "Hazine Sandığı açıldı: +%d Altın ve +%d Yıldız Çeliği!%s" % [gold_gain, 1 * mult, zone_tag])

	queue_free()
