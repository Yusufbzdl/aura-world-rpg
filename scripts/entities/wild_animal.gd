class_name WildAnimal
extends Node3D
## Açık dünyada dolaşan / süzülen barışçıl hayvanlar (Leylek/Kuşlar ve Orman Geyiği/Tavşanları).

var is_flying: bool = false
var _origin: Vector3
var _angle: float = 0.0
var _speed: float = 1.2
var _radius: float = 8.0


func setup(p_flying: bool, model_path: String, p_radius: float = 8.0) -> void:
	is_flying = p_flying
	_radius = p_radius
	_angle = randf() * TAU

	if ResourceLoader.exists(model_path):
		var packed := load(model_path) as PackedScene
		if packed:
			var inst := packed.instantiate() as Node3D
			add_child(inst)
			_normalize_scale(inst, 0.85 if is_flying else 1.0)
			_play_first_anim(inst)


func _ready() -> void:
	_origin = global_position


func _process(delta: float) -> void:
	_angle += delta * (_speed / maxf(2.0, _radius))
	var next_pos := _origin + Vector3(cos(_angle) * _radius, 0.0, sin(_angle) * _radius)
	if is_flying:
		next_pos.y += sin(_angle * 3.0) * 1.2
	var dir := next_pos - global_position
	if dir.length_squared() > 0.0001:
		look_at(next_pos, Vector3.UP)
	global_position = next_pos


func _normalize_scale(root: Node3D, target_size: float) -> void:
	var best := 0.0
	for child in root.get_children():
		if child is MeshInstance3D and (child as MeshInstance3D).mesh:
			var sz := (child as MeshInstance3D).mesh.get_aabb().size
			best = maxf(best, maxf(sz.x, maxf(sz.y, sz.z)))
	if best > 2.5:
		root.scale = Vector3.ONE * (target_size / best)


func _play_first_anim(node: Node) -> void:
	if node is AnimationPlayer:
		var ap := node as AnimationPlayer
		if ap.get_animation_list().size() > 0:
			var aname := ap.get_animation_list()[0]
			var anim := ap.get_animation(aname)
			if anim:
				anim.loop_mode = Animation.LOOP_LINEAR
			ap.play(aname)
		return
	for c in node.get_children():
		_play_first_anim(c)
