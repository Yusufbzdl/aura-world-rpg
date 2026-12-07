class_name SkillVFX
extends RefCounted
## 3D Savaş & Elemental Kombo VFX sistemi: GPUParticles3D, kılıç savurma izi ve uçan büyü mermisi.


static func get_skill_color(support_tag: String) -> Color:
	match support_tag:
		"water_vortex": return Color(0.18, 0.82, 1.0)
		"flame_shield": return Color(1.0, 0.36, 0.08)
		"shield_wall": return Color(0.35, 0.68, 1.0)
		"star_crystal": return Color(0.85, 0.42, 1.0)
		_: return Color(1.0, 0.85, 0.28)


static func spawn_weapon_slash(parent: Node3D, origin: Vector3, forward: Vector3, support_tag: String) -> void:
	if parent == null:
		return
	var color := get_skill_color(support_tag)
	var fx := Node3D.new()
	fx.position = origin + Vector3(0, 1.15, 0) + forward * 1.05
	parent.add_child(fx)
	if forward.length_squared() > 0.01:
		fx.look_at(fx.position + forward, Vector3.UP)
	fx.rotation_degrees.z = -35.0

	var slash := MeshInstance3D.new()
	var torus := TorusMesh.new()
	torus.inner_radius = 0.95
	torus.outer_radius = 1.28
	torus.rings = 16
	torus.ring_segments = 6
	slash.mesh = torus
	slash.scale = Vector3(1.2, 0.16, 0.85)

	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.albedo_color = Color(color.r, color.g, color.b, 0.95)
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	slash.material_override = mat
	fx.add_child(slash)

	# Yerde dönen büyü rün halkası + yükselen enerji sütunu
	var rune_ring := MeshInstance3D.new()
	var r_torus := TorusMesh.new()
	r_torus.inner_radius = 1.15
	r_torus.outer_radius = 1.32
	rune_ring.mesh = r_torus
	rune_ring.position = Vector3(0, -1.0, -0.8)
	var r_mat := mat.duplicate()
	r_mat.albedo_color = Color(color.r, color.g, color.b, 0.75)
	rune_ring.material_override = r_mat
	fx.add_child(rune_ring)

	var pillar := MeshInstance3D.new()
	var cyl := CylinderMesh.new()
	cyl.top_radius = 0.45
	cyl.bottom_radius = 0.95
	cyl.height = 2.8
	pillar.mesh = cyl
	pillar.position = Vector3(0, 0.3, -0.8)
	var p_mat := mat.duplicate()
	p_mat.albedo_color = Color(color.r, color.g, color.b, 0.25)
	pillar.material_override = p_mat
	fx.add_child(pillar)

	var light := OmniLight3D.new()
	light.light_color = color
	light.omni_range = 7.0
	light.light_energy = 3.0
	fx.add_child(light)

	var tw := fx.create_tween()
	tw.set_parallel(true)
	tw.tween_property(slash, "rotation_degrees:y", 110.0, 0.22).from(-70.0)
	tw.tween_property(slash, "scale", Vector3(1.65, 0.08, 1.1), 0.22)
	tw.tween_property(mat, "albedo_color:a", 0.0, 0.26)
	tw.tween_property(rune_ring, "scale", Vector3(1.8, 1.0, 1.8), 0.38)
	tw.tween_property(rune_ring, "rotation_degrees:y", 180.0, 0.38)
	tw.tween_property(r_mat, "albedo_color:a", 0.0, 0.38)
	tw.tween_property(pillar, "scale", Vector3(1.3, 1.4, 1.3), 0.38)
	tw.tween_property(p_mat, "albedo_color:a", 0.0, 0.38)
	tw.tween_property(light, "light_energy", 0.0, 0.38)
	tw.chain().tween_callback(fx.queue_free)


static func spawn_skill_particles(parent: Node3D, pos: Vector3, support_tag: String, amount: int = 32) -> void:
	if parent == null:
		return
	var color := get_skill_color(support_tag)
	var particles := GPUParticles3D.new()
	particles.position = pos
	particles.amount = amount
	particles.lifetime = 0.65
	particles.one_shot = true
	particles.explosiveness = 0.9
	particles.emitting = true

	var p_mat := ParticleProcessMaterial.new()
	p_mat.direction = Vector3(0, 1, 0)
	p_mat.spread = 160.0
	p_mat.initial_velocity_min = 3.0
	p_mat.initial_velocity_max = 7.5
	p_mat.gravity = Vector3(0, -4.0, 0)
	p_mat.damping_min = 1.5
	p_mat.damping_max = 3.0
	p_mat.scale_min = 0.6
	p_mat.scale_max = 1.4
	p_mat.color = color
	particles.process_material = p_mat

	var draw_mesh := SphereMesh.new()
	draw_mesh.radius = 0.09
	draw_mesh.height = 0.18
	var draw_mat := StandardMaterial3D.new()
	draw_mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	draw_mat.albedo_color = color
	draw_mesh.material = draw_mat
	particles.draw_pass_1 = draw_mesh

	parent.add_child(particles)
	var timer := parent.get_tree().create_timer(1.1)
	timer.timeout.connect(func():
		if is_instance_valid(particles):
			particles.queue_free()
	)


static func spawn_projectile_to_target(
	parent: Node3D,
	start_pos: Vector3,
	target_pos: Vector3,
	support_tag: String,
	is_combo: bool,
	on_impact: Callable
) -> void:
	if parent == null:
		if on_impact.is_valid():
			on_impact.call()
		return

	var color := get_skill_color(support_tag)
	var proj := Node3D.new()
	proj.position = start_pos
	parent.add_child(proj)

	var orb := MeshInstance3D.new()
	var sph := SphereMesh.new()
	sph.radius = 0.35 if is_combo else 0.22
	sph.height = sph.radius * 2.0
	orb.mesh = sph
	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.albedo_color = color
	orb.material_override = mat
	proj.add_child(orb)

	var light := OmniLight3D.new()
	light.light_color = color
	light.omni_range = 8.0
	light.light_energy = 3.0
	proj.add_child(light)

	var trail := GPUParticles3D.new()
	trail.amount = 20
	trail.lifetime = 0.35
	var t_mat := ParticleProcessMaterial.new()
	t_mat.spread = 25.0
	t_mat.initial_velocity_min = 0.5
	t_mat.initial_velocity_max = 1.5
	t_mat.gravity = Vector3.ZERO
	t_mat.color = color
	trail.process_material = t_mat
	var t_mesh := SphereMesh.new()
	t_mesh.radius = 0.07
	t_mesh.height = 0.14
	t_mesh.material = mat
	trail.draw_pass_1 = t_mesh
	proj.add_child(trail)

	var tw := proj.create_tween()
	tw.tween_property(proj, "position", target_pos, 0.26).set_trans(Tween.TRANS_QUAD)
	tw.tween_callback(func():
		spawn_skill_particles(parent, target_pos, support_tag, 52 if is_combo else 28)
		if on_impact.is_valid():
			on_impact.call()
		proj.queue_free()
	)


static func spawn_damage_number(parent: Node3D, pos: Vector3, amount: int, is_combo: bool = false, is_player_hit: bool = false) -> void:
	if parent == null:
		return
	var lbl := Label3D.new()
	lbl.text = ("CRIT! %d" % amount) if is_combo else str(amount)
	lbl.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	lbl.no_depth_test = true
	lbl.font_size = 54 if is_combo else 40
	lbl.outline_size = 10
	lbl.outline_modulate = Color(0.04, 0.05, 0.08, 0.95)
	if is_player_hit:
		lbl.modulate = Color(1.0, 0.28, 0.28)
	elif is_combo:
		lbl.modulate = Color(1.0, 0.82, 0.18)
	else:
		lbl.modulate = Color(0.88, 0.96, 1.0)

	var jitter := Vector3(randf_range(-0.45, 0.45), randf_range(0.0, 0.25), randf_range(-0.45, 0.45))
	lbl.position = pos + jitter
	parent.add_child(lbl)

	var tw := lbl.create_tween()
	tw.set_parallel(true)
	tw.tween_property(lbl, "position:y", lbl.position.y + 1.35, 0.72).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	tw.tween_property(lbl, "scale", Vector3.ONE * (1.28 if is_combo else 1.12), 0.14).from(Vector3.ONE * 0.65)
	tw.tween_property(lbl, "modulate:a", 0.0, 0.42).set_delay(0.30)
	tw.chain().tween_callback(lbl.queue_free)


static func spawn_shockwave_ring(parent: Node3D, pos: Vector3, radius: float, color: Color) -> void:
	if parent == null:
		return
	var ring := MeshInstance3D.new()
	var torus := TorusMesh.new()
	torus.inner_radius = 0.78
	torus.outer_radius = 1.0
	torus.rings = 24
	torus.ring_segments = 6
	ring.mesh = torus
	ring.position = pos
	ring.scale = Vector3(0.3, 0.25, 0.3)

	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.albedo_color = Color(color.r, color.g, color.b, 0.88)
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	ring.material_override = mat
	parent.add_child(ring)

	var tw := ring.create_tween()
	tw.set_parallel(true)
	tw.tween_property(ring, "scale", Vector3(radius, 0.15, radius), 0.36).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	tw.tween_property(mat, "albedo_color:a", 0.0, 0.36)
	tw.chain().tween_callback(ring.queue_free)
