extends Control
## GDD V1.0 — Kuluçka, Öz Enjeksiyonu, Sentez & Unvan Rezonans Yuvası [K].

@onready var egg_info_label: Label = %EggInfoLabel
@onready var essence_list: VBoxContainer = %EssenceList
@onready var title_list: VBoxContainer = %TitleList
@onready var status_label: Label = %EggStatusLabel


func _ready() -> void:
	GameState.egg_updated.connect(_refresh)
	GameState.currency_changed.connect(func(_g, _d, _s): _refresh())
	GameState.combat_mode_changed.connect(func(_m): _refresh())
	_refresh()


func _refresh() -> void:
	var egg := GameState.active_egg
	if egg:
		egg_info_label.text = "%s (T%d)\nElement: %s | Kuluçka: %.1f%% %s\nKopyalanan Pasif: %s\nYedek Yumurta: %d | Çekirdek: %s" % [
			egg.egg_name,
			egg.synthesis_tier,
			egg.get_element_label(),
			egg.incubation_progress,
			"[ÇATLADI!]" if egg.is_hatched else "",
			egg.copied_passive,
			GameState.spare_eggs.size(),
			"Ruh Bağı (Korunur)" if egg.is_soul_bound else "Geçici"
		]

	for c in essence_list.get_children():
		c.queue_free()
	for ess_name in GameState.aura_essences.keys():
		var qty := int(GameState.aura_essences[ess_name])
		var row := HBoxContainer.new()
		var lbl := Label.new()
		lbl.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		lbl.text = "%s (x%d)" % [ess_name, qty]
		var btn := Button.new()
		btn.text = "Enjekte Et"
		btn.disabled = qty <= 0
		btn.pressed.connect(func(): status_label.text = GameState.inject_essence_into_egg(ess_name))
		row.add_child(lbl)
		row.add_child(btn)
		essence_list.add_child(row)

	for c in title_list.get_children():
		c.queue_free()
	var header_lbl := Label.new()
	header_lbl.text = "Aktif Rezonans Yuvası: %d / %d" % [GameState.active_titles.size(), GameState.max_active_title_slots]
	title_list.add_child(header_lbl)

	for t in GameState.earned_titles:
		var is_active: bool = t["id"] in GameState.active_titles
		var btn := Button.new()
		btn.text = "%s %s (+%d CP)" % ["[AKTİF]" if is_active else "[Boş]", t["name"], int(t["cp_bonus"])]
		btn.pressed.connect(func(): status_label.text = GameState.toggle_title_slot(t["id"]))
		title_list.add_child(btn)

	UIThemeHelper.apply_modal_theme(self)


func _on_synthesize_pressed() -> void:
	status_label.text = GameState.synthesize_eggs()


func _on_mode_pressed(mode_idx: int) -> void:
	GameState.set_combat_mode(mode_idx as GameState.CompanionCombatMode)
	status_label.text = "Çağrı Modu güncellendi!"


func _on_close_pressed() -> void:
	hide()
