class_name MinimapRadar
extends Control
## Sağ üst Dünya Haritası Radarı: Aura Kalesi (Altın), Zindan Portalları (Mor),
## Canavarlar (Kırmızı), Ay Kristali/Sandık (Camgöbeği) ve Oyuncu yön oku.

const RADAR_RADIUS: float = 74.0
const WORLD_RANGE: float = 115.0


func _process(_delta: float) -> void:
	queue_redraw()


func _draw() -> void:
	var center := size * 0.5
	draw_circle(center, RADAR_RADIUS, Color(0.05, 0.08, 0.15, 0.88))
	draw_arc(center, RADAR_RADIUS, 0.0, TAU, 56, Color(0.22, 0.74, 0.97, 0.9), 2.5)
	draw_arc(center, RADAR_RADIUS * 0.5, 0.0, TAU, 40, Color(0.22, 0.74, 0.97, 0.22), 1.0)

	var player := get_tree().get_first_node_in_group("player") as Node3D
	if player == null:
		return
	var p_pos := Vector2(player.global_position.x, player.global_position.z)

	# Aura Kalesi (Altın)
	var citadel_rel := (Vector2(0.0, -48.0) - p_pos) / WORLD_RANGE * RADAR_RADIUS
	if citadel_rel.length() <= RADAR_RADIUS - 5.0:
		draw_circle(center + citadel_rel, 5.0, Color(0.98, 0.75, 0.15))

	# Toplanabilir Kristaller / Sandıklar (Açık Mavi)
	for c in get_tree().get_nodes_in_group("collectibles"):
		if c is Node3D and is_instance_valid(c):
			var c_pos := Vector2((c as Node3D).global_position.x, (c as Node3D).global_position.z)
			var rel := (c_pos - p_pos) / WORLD_RANGE * RADAR_RADIUS
			if rel.length() <= RADAR_RADIUS - 4.0:
				draw_circle(center + rel, 2.8, Color(0.35, 0.92, 1.0))

	# Zindan Portalları (Mor)
	for pt in get_tree().get_nodes_in_group("dungeon_portals"):
		if pt is Node3D and is_instance_valid(pt):
			var pt_pos := Vector2((pt as Node3D).global_position.x, (pt as Node3D).global_position.z)
			var rel := (pt_pos - p_pos) / WORLD_RANGE * RADAR_RADIUS
			if rel.length() <= RADAR_RADIUS - 5.0:
				draw_circle(center + rel, 4.8, Color(0.72, 0.35, 1.0))

	# Canavarlar (Kırmızı)
	for e in get_tree().get_nodes_in_group("wild_enemies"):
		if e is Node3D and is_instance_valid(e):
			var e_pos := Vector2((e as Node3D).global_position.x, (e as Node3D).global_position.z)
			var rel := (e_pos - p_pos) / WORLD_RANGE * RADAR_RADIUS
			if rel.length() <= RADAR_RADIUS - 4.0:
				var is_elite := e is WildEnemy and (e as WildEnemy).enemy_name.contains("Elit")
				draw_circle(center + rel, 4.2 if is_elite else 3.2, Color(1.0, 0.22, 0.22))

	# Merkezdeki oyuncu yön oku
	var yaw := -player.rotation.y
	var tip := center + Vector2(sin(yaw), -cos(yaw)) * 10.0
	var left := center + Vector2(sin(yaw - 2.3), -cos(yaw - 2.3)) * 6.5
	var right := center + Vector2(sin(yaw + 2.3), -cos(yaw + 2.3)) * 6.5
	draw_colored_polygon(PackedVector2Array([tip, left, right]), Color(0.25, 0.88, 1.0))
