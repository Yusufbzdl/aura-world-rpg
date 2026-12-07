extends Control
## Kıta Haritası, Hızlı Seyahat (Fast Travel), Yoldaş Bağ Kartı & Ayarlar (V2.0 — Kısayol: M).

@onready var companion_card_label: Label = %CompanionCardLabel
@onready var ai_toggle: CheckButton = %LocalAIToggle
@onready var map_status_label: Label = %MapStatusLabel


func _ready() -> void:
	GameState.companion_updated.connect(func(_c): _refresh_companion())
	ai_toggle.button_pressed = ModLoader.local_ai_enabled
	_refresh_companion()
	UIThemeHelper.apply_modal_theme(self)


func _refresh_companion() -> void:
	var c := GameState.active_companion
	if c == null:
		companion_card_label.text = "Bağlı yoldaş yok."
		return
	companion_card_label.text = "Yoldaş: %s [%s Derece]\nBağ Puanı: %d | CP: %d\nSevgi: %d | Zeka: %d | Çeviklik: %d | Karizma: %d | Sadakat: %d\nB+ Uçuş Kilidi: %s" % [
		c.display_name, c.get_grade_label(), c.bond_points, c.calculate_combat_power(),
		c.love, c.intelligence, c.agility, c.charisma, c.loyalty,
		"Açık" if c.can_fly_or_mount() else "Kapalı"
	]


func _on_fast_travel_pressed(dest_name: String, pos: Vector3) -> void:
	GameState.teleport_requested.emit(pos)
	map_status_label.text = "Hızlı Seyahat: %s konumuna ışınlanıldı." % dest_name
	hide()


func _on_enter_dungeon_pressed() -> void:
	hide()
	GameState.scene_switch_requested.emit("res://scenes/world/dungeon_golem.tscn")


func _on_sky_seal_pressed() -> void:
	if GameState.complete_quest_chapter(5):
		NetworkManager.send_chat_message("Sistem", "Bölüm 5 Tamamlandı! Gökyüzü Mührü kırıldı, B+ yoldaş uçuşu açıldı!")
		map_status_label.text = "Gökyüzü Mührü kırıldı!"
	else:
		map_status_label.text = "Önce Bölüm 1-4 görevlerini tamamlamalısınız."


func _on_local_ai_toggled(toggled_on: bool) -> void:
	ModLoader.local_ai_enabled = toggled_on
	map_status_label.text = "Yerel Yapay Zeka (Ollama/Whisper) Sesli Komut: %s" % ("Açık" if toggled_on else "Kapalı")


func _on_close_pressed() -> void:
	hide()
