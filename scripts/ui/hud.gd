extends CanvasLayer
## Oyun içi HUD (V2.0): Üst menü, sol üst HP/Stamina/Yoldaş, sol alt 4 sekmeli sohbet,
## sağ alt dinamik yetenek çubuğu ve [I] Envanter / [C] Zanaat / [M] Harita kısayolları.

const SUMMON_UI_SCENE := preload("res://scenes/ui/summon_altar_ui.tscn")
const MARKET_UI_SCENE := preload("res://scenes/ui/market_leaderboard_ui.tscn")
const INVENTORY_UI_SCENE := preload("res://scenes/ui/inventory_ui.tscn")
const CRAFTING_UI_SCENE := preload("res://scenes/ui/crafting_ui.tscn")
const MAP_UI_SCENE := preload("res://scenes/ui/world_map_ui.tscn")
const EGG_UI_SCENE := preload("res://scenes/ui/egg_synthesis_ui.tscn")
const STORY_UI_SCENE := preload("res://scenes/ui/story_journal_ui.tscn")

@onready var top_info_label: Label = %TopInfoLabel
@onready var hp_bar: ProgressBar = %PlayerHPBar
@onready var stamina_bar: ProgressBar = %PlayerStaminaBar
@onready var companion_hud_label: Label = %CompanionHUDLabel
@onready var zone_label: Label = %ZoneStatusLabel
@onready var chat_log: RichTextLabel = %ChatLog
@onready var chat_input: LineEdit = %ChatInput
@onready var active_quest_label: Label = %ActiveQuestLabel
@onready var dungeon_btn: Button = %DungeonToggleBtn
@onready var minimap_radar: Control = $MinimapRadar
@onready var skill_buttons: Array[Button] = [%Btn1, %Btn2, %Btn3, %Btn4]

var summon_ui: Control
var market_ui: Control
var inventory_ui: Control
var crafting_ui: Control
var map_ui: Control
var egg_ui: Control
var story_ui: Control
var current_chat_channel: String = "Global"


func _ready() -> void:
	GameState.currency_changed.connect(_refresh_top_bar)
	GameState.class_changed.connect(_on_class_changed)
	GameState.quest_completed.connect(_on_quest_completed)
	GameState.companion_updated.connect(func(_c): _refresh_companion_hud())
	GameState.egg_updated.connect(_refresh_companion_hud)
	GameState.combat_mode_changed.connect(func(_m):
		_refresh_companion_hud()
		_refresh_active_quest()
	)
	NetworkManager.chat_message_received.connect(_on_chat_message_received)

	_refresh_top_bar(GameState.gold, GameState.diamonds, GameState.star_dust)
	_refresh_companion_hud()
	_refresh_skill_buttons()
	_refresh_active_quest()
	_style_status_bars()
	_disable_hud_button_focus()

	var parent_scene := get_parent()
	if parent_scene:
		if parent_scene.name == "DungeonGolem":
			dungeon_btn.text = "Aura Kalesi"
			if minimap_radar:
				minimap_radar.visible = false
		else:
			dungeon_btn.text = "Zindan"
			if minimap_radar:
				minimap_radar.visible = true
		if parent_scene.has_node("Player"):
			var p := parent_scene.get_node("Player") as PlayerController
			if p:
				p.stats_changed.connect(_on_player_stats_changed)


func _disable_hud_button_focus() -> void:
	for btn in get_node("TopBar/HBox").get_children():
		if btn is Button:
			(btn as Button).focus_mode = Control.FOCUS_NONE
	for btn in get_node("ChatPanel/VBoxContainer/ChannelsRow").get_children():
		if btn is Button:
			(btn as Button).focus_mode = Control.FOCUS_NONE
	for btn in skill_buttons:
		if btn:
			btn.focus_mode = Control.FOCUS_NONE


func _style_status_bars() -> void:
	var bg := StyleBoxFlat.new()
	bg.bg_color = Color(0.08, 0.10, 0.16, 0.9)
	bg.set_corner_radius_all(4)

	var hp_fill := StyleBoxFlat.new()
	hp_fill.bg_color = Color(0.16, 0.78, 0.38, 1.0)
	hp_fill.set_corner_radius_all(4)
	hp_bar.add_theme_stylebox_override("background", bg)
	hp_bar.add_theme_stylebox_override("fill", hp_fill)

	var stam_fill := StyleBoxFlat.new()
	stam_fill.bg_color = Color(0.95, 0.68, 0.16, 1.0)
	stam_fill.set_corner_radius_all(4)
	stamina_bar.add_theme_stylebox_override("background", bg)
	stamina_bar.add_theme_stylebox_override("fill", stam_fill)


func _process(_delta: float) -> void:
	var parent_scene := get_parent()
	if parent_scene and parent_scene.name == "DungeonGolem":
		zone_label.text = "[Zindan • Golem Arenası]"
		zone_label.modulate = Color(0.82, 0.45, 1.0)
		return
	var p := get_tree().get_first_node_in_group("player") as Node3D
	if p:
		var dist := Vector2(p.global_position.x, p.global_position.z).length()
		if dist < 58.0:
			zone_label.text = "[Güvenli Bölge • Mavi]"
			zone_label.modulate = Color(0.35, 0.85, 1.0)
		elif dist < 140.0:
			zone_label.text = "[Sınır Bölgesi • Sarı]"
			zone_label.modulate = Color(1.0, 0.80, 0.22)
		else:
			zone_label.text = "[Tehlikeli Bölge • Kırmızı (2x)]"
			zone_label.modulate = Color(1.0, 0.30, 0.30)


func _unhandled_input(event: InputEvent) -> void:
	var focus_owner := get_viewport().gui_get_focus_owner()
	if chat_input.has_focus() or focus_owner is LineEdit or focus_owner is TextEdit:
		return
	if event is InputEventKey and event.pressed and not event.echo:
		match event.keycode:
			KEY_I:
				_on_open_inventory_pressed()
			KEY_C:
				_on_open_crafting_pressed()
			KEY_M:
				_on_open_map_pressed()
			KEY_K:
				_on_open_egg_pressed()
			KEY_J:
				_on_open_story_pressed()


func _on_player_stats_changed(hp: float, max_hp: float, stamina: float, max_stamina: float) -> void:
	hp_bar.max_value = max_hp
	hp_bar.value = hp
	stamina_bar.max_value = max_stamina
	stamina_bar.value = stamina


func _refresh_companion_hud() -> void:
	var c := GameState.active_companion
	var egg := GameState.active_egg
	var mode_names := ["Öncü", "Sürü", "Zırh Füzyonu"]
	var mode_txt: String = mode_names[int(GameState.combat_mode)]
	var egg_txt := "%.0f%%" % egg.incubation_progress if egg else "0%"
	if c:
		companion_hud_label.text = "%s [%s] | Kuluçka: %s | Mod: %s" % [c.display_name, c.get_grade_label(), egg_txt, mode_txt]
	else:
		companion_hud_label.text = "Yoldaş: Yok | Kuluçka: %s" % egg_txt


func _refresh_top_bar(gold: int, diamonds: int, _star_dust: int) -> void:
	var cls_name := GameState.active_class.display_name if GameState.active_class else "Savaşçı"
	top_info_label.text = "Lv.%d %s | Unvan:%d/%d | CP:%d | Altın:%d | Elmas:%d" % [
		GameState.player_level,
		cls_name,
		GameState.active_titles.size(),
		GameState.max_active_title_slots,
		GameState.get_total_combat_power(),
		gold,
		diamonds
	]


func _refresh_skill_buttons() -> void:
	if GameState.active_class == null:
		return
	var skills := GameState.active_class.active_skills
	for i in skill_buttons.size():
		var skill_name := skills[i] if i < skills.size() else "Yetenek %d" % (i + 1)
		skill_buttons[i].text = "[%d] %s" % [i + 1, skill_name]


func _refresh_active_quest() -> void:
	var q := GameState.get_current_active_quest()
	var mode_names := ["Öncü", "Sürü", "Zırh Füzyonu"]
	var mode_txt: String = mode_names[int(GameState.combat_mode)]
	if q:
		active_quest_label.text = "%s: %s  |  [F] Mod: %s | [Q] Parry" % [q.title, q.objective_desc, mode_txt]
	else:
		active_quest_label.text = "Tüm görevler tamamlandı!  |  [F] Mod: %s | [Q] Parry" % mode_txt


func _on_class_changed(_new_class: ClassData) -> void:
	_refresh_top_bar(GameState.gold, GameState.diamonds, GameState.star_dust)
	_refresh_skill_buttons()


func _on_quest_completed(_chapter: int, _unlocked_system: String) -> void:
	_refresh_active_quest()


func _on_chat_message_received(channel: String, sender: String, message: String) -> void:
	chat_log.append_text("[%s] %s: %s\n" % [channel, sender, message])


func _on_chat_input_submitted(new_text: String) -> void:
	NetworkManager.send_chat_message(current_chat_channel, new_text)
	chat_input.clear()


func _on_channel_selected(channel_name: String) -> void:
	current_chat_channel = channel_name
	chat_input.placeholder_text = "%s kanalına mesaj yazın..." % channel_name


func has_open_modal() -> bool:
	for modal in [summon_ui, market_ui, inventory_ui, crafting_ui, map_ui, egg_ui, story_ui]:
		if modal and modal.visible:
			return true
	return false


func close_all_modals() -> void:
	_hide_all_modals(null)
	_sync_mouse_mode()


func _hide_all_modals(except: Control = null) -> void:
	for modal in [summon_ui, market_ui, inventory_ui, crafting_ui, map_ui, egg_ui, story_ui]:
		if modal and modal != except:
			modal.hide()


func _toggle_modal(modal_ref: Control, scene: PackedScene) -> Control:
	if modal_ref == null:
		modal_ref = scene.instantiate()
		modal_ref.visibility_changed.connect(_on_modal_visibility_changed)
		modal_ref.z_index = 50
		add_child(modal_ref)
	else:
		modal_ref.visible = not modal_ref.visible
	_hide_all_modals(modal_ref)
	var focus_owner := get_viewport().gui_get_focus_owner()
	if focus_owner and (not modal_ref.visible or not modal_ref.is_ancestor_of(focus_owner)):
		focus_owner.release_focus()
	_sync_mouse_mode()
	return modal_ref


func _on_modal_visibility_changed() -> void:
	_sync_mouse_mode()


func _sync_mouse_mode() -> void:
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE if has_open_modal() else Input.MOUSE_MODE_CAPTURED


func _on_open_summon_altar_pressed() -> void:
	summon_ui = _toggle_modal(summon_ui, SUMMON_UI_SCENE)


func _on_open_market_pressed() -> void:
	market_ui = _toggle_modal(market_ui, MARKET_UI_SCENE)


func _on_open_inventory_pressed() -> void:
	inventory_ui = _toggle_modal(inventory_ui, INVENTORY_UI_SCENE)


func _on_open_crafting_pressed() -> void:
	crafting_ui = _toggle_modal(crafting_ui, CRAFTING_UI_SCENE)


func _on_open_map_pressed() -> void:
	map_ui = _toggle_modal(map_ui, MAP_UI_SCENE)


func _on_open_egg_pressed() -> void:
	egg_ui = _toggle_modal(egg_ui, EGG_UI_SCENE)


func _on_open_story_pressed() -> void:
	story_ui = _toggle_modal(story_ui, STORY_UI_SCENE)


func _on_dungeon_toggle_pressed() -> void:
	var parent_scene := get_parent()
	if parent_scene and parent_scene.name == "DungeonGolem":
		GameState.scene_switch_requested.emit("res://scenes/world/aura_world_hub.tscn")
	else:
		GameState.scene_switch_requested.emit("res://scenes/world/dungeon_golem.tscn")


func _on_skill_button_pressed(slot: int, tag: String) -> void:
	var parent_scene := get_parent()
	if parent_scene and parent_scene.has_node("Player"):
		var player := parent_scene.get_node("Player") as PlayerController
		if player:
			player.cast_support_skill(slot, tag)
