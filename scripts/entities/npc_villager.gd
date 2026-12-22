class_name NPCVillager
extends Node3D
## Senaryoya uygun etkileşimli 3D NPC (Demirci Usta, Simyacı, Tüccar, Nöbetçi, Zindan Rehberi).

var npc_name: String = "Köylü"
var npc_role: String = ""
var dialogue_line: String = ""
var chapter_dialogues: Dictionary = {}
var quest_chapter_trigger: int = 0
var _talked_recently: bool = false


func setup(
	p_name: String,
	p_role: String,
	p_dialogue: String,
	model_path: String,
	p_chapter: int = 0,
	facing_deg: float = 0.0,
	p_chapter_dialogues: Dictionary = {}
) -> void:
	npc_name = p_name
	npc_role = p_role
	dialogue_line = p_dialogue
	chapter_dialogues = p_chapter_dialogues
	quest_chapter_trigger = p_chapter
	rotation_degrees.y = facing_deg

	if ResourceLoader.exists(model_path):
		var packed := load(model_path) as PackedScene
		if packed:
			var inst := packed.instantiate() as Node3D
			add_child(inst)
			_play_idle(inst)

	# İsim & Rol tabelası
	var lbl := Label3D.new()
	lbl.text = "%s\n[%s]" % [npc_name, npc_role]
	lbl.position = Vector3(0, 2.35, 0)
	lbl.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	lbl.font_size = 38
	lbl.outline_size = 6
	lbl.modulate = Color(1.0, 0.90, 0.55)
	add_child(lbl)

	# Etkileşim alanı
	var area := Area3D.new()
	var col := CollisionShape3D.new()
	var sph := SphereShape3D.new()
	sph.radius = 2.6
	col.shape = sph
	area.add_child(col)
	area.body_entered.connect(_on_body_entered)
	add_child(area)


func _play_idle(root: Node) -> void:
	var ap := _find_ap(root)
	if ap == null:
		return
	for anim_name in ap.get_animation_list():
		if "idle" in anim_name.to_lower():
			var anim := ap.get_animation(anim_name)
			if anim:
				anim.loop_mode = Animation.LOOP_LINEAR
			ap.play(anim_name)
			return


func _find_ap(node: Node) -> AnimationPlayer:
	if node is AnimationPlayer:
		return node as AnimationPlayer
	for c in node.get_children():
		var found := _find_ap(c)
		if found:
			return found
	return null


func _on_body_entered(body: Node3D) -> void:
	if not (body is PlayerController) or _talked_recently:
		return
	_talked_recently = true
	var active_q := GameState.get_current_active_quest()
	var active_ch := active_q.chapter if active_q else 999
	var line_to_say := dialogue_line
	if chapter_dialogues.has(active_ch):
		line_to_say = str(chapter_dialogues[active_ch])
	elif active_ch == 999 and chapter_dialogues.has(999):
		line_to_say = str(chapter_dialogues[999])

	NetworkManager.send_chat_message("Bölge", "%s: \"%s\"" % [npc_name, line_to_say])
	if quest_chapter_trigger > 0:
		if GameState.complete_quest_chapter(quest_chapter_trigger):
			NetworkManager.send_chat_message("Sistem", "Bölüm %d Görevi Tamamlandı! Ödüller envanterine ve hesabına eklendi." % quest_chapter_trigger)

	var timer := get_tree().create_timer(4.0)
	timer.timeout.connect(func(): _talked_recently = false)
