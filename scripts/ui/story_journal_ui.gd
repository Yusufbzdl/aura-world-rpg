extends Control
## Hikâye ve Görev Günlüğü (Kısayol: J) — Aura Kıtası kroniği ve Bölüm 1-6 takibi.

@onready var prologue_label: Label = %PrologueLabel
@onready var chapter_list: VBoxContainer = %ChapterList
@onready var status_label: Label = %StoryStatusLabel


func _ready() -> void:
	GameState.quest_completed.connect(func(_ch, _sys): _refresh())
	_refresh()


func _refresh() -> void:
	prologue_label.text = "AURA KRONİĞİ: Asırlar önce Aura Kıtası'nı koruyan Gökyüzü Mührü, Hiçlik Fırtınası ile çatladı. Başkent Aura Kalesi ayakta kalan son sığınak. Ruh Bağlı Aura Yumurtan ve yoldaşınla uyanan yeni Aura Muhafızı olarak mührü onarmak senin elinde."

	for c in chapter_list.get_children():
		c.queue_free()

	var active_q := GameState.get_current_active_quest()
	var active_ch := active_q.chapter if active_q else 999
	var completed_count := 0

	for q in GameState.mandatory_quests:
		if q.is_completed:
			completed_count += 1
		var card := PanelContainer.new()
		var vb := VBoxContainer.new()
		vb.add_theme_constant_override("separation", 4)

		var state_tag := "[KİLİTLİ]"
		var title_color := Color(0.65, 0.72, 0.85)
		if q.is_completed:
			state_tag = "[TAMAMLANDI]"
			title_color = Color(0.32, 0.92, 0.55)
		elif q.chapter == active_ch:
			state_tag = "[AKTİF BÖLÜM]"
			title_color = Color(1.0, 0.84, 0.25)

		var header := Label.new()
		header.text = "%s  %s  (Rehber: %s)" % [state_tag, q.title, q.chapter_speaker]
		header.modulate = title_color
		vb.add_child(header)

		var lore := Label.new()
		lore.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		lore.text = q.story_lore if (q.is_completed or q.chapter == active_ch) else "Bu bölümün hikâyesi önceki görev tamamlandığında açılacak."
		lore.modulate = Color(0.86, 0.90, 0.98)
		vb.add_child(lore)

		var obj := Label.new()
		obj.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		obj.text = "Hedef: %s\nÖdül: %s" % [q.objective_desc, q.reward_desc]
		obj.modulate = Color(0.62, 0.82, 1.0)
		vb.add_child(obj)

		card.add_child(vb)
		chapter_list.add_child(card)

	if active_q:
		status_label.text = "İlerleme: %d / %d Bölüm Tamamlandı — Aktif: %s" % [completed_count, GameState.mandatory_quests.size(), active_q.title]
	else:
		status_label.text = "AURA EFSANESİ! Tüm %d hikâye bölümü tamamlandı — Gökyüzü ve kıta artık özgür!" % GameState.mandatory_quests.size()

	UIThemeHelper.apply_modal_theme(self)


func _on_close_pressed() -> void:
	hide()
