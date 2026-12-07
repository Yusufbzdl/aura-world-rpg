class_name WorldMapCanvas
extends Control
## [M] Dünya Haritası ekranındaki canlı 2D topografik kıta haritası çizimi.

const MAP_RANGE: float = 130.0


func _process(_delta: float) -> void:
	if is_visible_in_tree():
		queue_redraw()


func _world_to_map(wx: float, wz: float) -> Vector2:
	var center := size * 0.5
	var scale_x := (size.x * 0.46) / MAP_RANGE
	var scale_y := (size.y * 0.46) / MAP_RANGE
	return center + Vector2(wx * scale_x, wz * scale_y)


func _draw() -> void:
	draw_rect(Rect2(Vector2.ZERO, size), Color(0.08, 0.16, 0.12, 0.96))
	draw_rect(Rect2(Vector2.ZERO, size), Color(0.22, 0.74, 0.97, 0.8), false, 2.0)

	# Aura Gölü
	draw_circle(_world_to_map(-30.0, 24.0), 16.0, Color(0.14, 0.52, 0.86, 0.85))
	# Taş yollar
	draw_line(_world_to_map(0, -45), _world_to_map(0, 38), Color(0.55, 0.56, 0.60, 0.7), 3.0)
	draw_line(_world_to_map(-42, 0), _world_to_map(42, 0), Color(0.55, 0.56, 0.60, 0.7), 3.0)

	# Başkent Aura Kalesi
	draw_circle(_world_to_map(0.0, -48.0), 7.5, Color(0.98, 0.75, 0.15))

	# Köy binaları
	for pos in [Vector2(-14, -16), Vector2(14, -16), Vector2(22, 12), Vector2(14, 24), Vector2(-16, -32), Vector2(-28, -12), Vector2(34, -10)]:
		var p := _world_to_map(pos.x, pos.y)
		draw_rect(Rect2(p - Vector2(4, 4), Vector2(8, 8)), Color(0.85, 0.62, 0.35))

	# Zindan Portalları (Mor)
	for pt in get_tree().get_nodes_in_group("dungeon_portals"):
		if pt is Node3D and is_instance_valid(pt):
			var p := _world_to_map((pt as Node3D).global_position.x, (pt as Node3D).global_position.z)
			draw_circle(p, 5.5, Color(0.75, 0.35, 1.0))

	# Canavarlar (Kırmızı)
	for e in get_tree().get_nodes_in_group("wild_enemies"):
		if e is Node3D and is_instance_valid(e):
			var p := _world_to_map((e as Node3D).global_position.x, (e as Node3D).global_position.z)
			if Rect2(Vector2.ZERO, size).has_point(p):
				draw_circle(p, 3.2, Color(1.0, 0.25, 0.25))

	# Oyuncu (Parlak camgöbeği)
	var player := get_tree().get_first_node_in_group("player") as Node3D
	if player:
		var pp := _world_to_map(player.global_position.x, player.global_position.z)
		draw_circle(pp, 5.5, Color(0.25, 0.92, 1.0))
