extends Control
## Envanter & Karakter Ekranı (V2.0 — Kısayol: I).

@onready var gear_list: VBoxContainer = %GearList
@onready var bag_grid: GridContainer = %BagGrid
@onready var status_label: Label = %InventoryStatusLabel


func _ready() -> void:
	GameState.inventory_changed.connect(_refresh)
	GameState.companion_updated.connect(func(_c): _refresh())
	_refresh()


func _refresh() -> void:
	for c in gear_list.get_children():
		c.queue_free()
	for slot_name in GameState.equipped_slots.keys():
		var lbl := Label.new()
		lbl.text = "%s: %s" % [slot_name, GameState.equipped_slots[slot_name]]
		gear_list.add_child(lbl)

	var cp_lbl := Label.new()
	var set_txt := "AKTİF (+%15 Hasar, +300 CP)" if GameState.has_set_bonus() else ("Pasif (%d/3)" % GameState.get_equipped_count())
	cp_lbl.text = "\nSet Bonusu: %s\nToplam Savaş Gücü (CP): %d" % [set_txt, GameState.get_total_combat_power()]
	gear_list.add_child(cp_lbl)

	for c in bag_grid.get_children():
		c.queue_free()

	for i in 24:
		var btn := Button.new()
		btn.custom_minimum_size = Vector2(130, 56)
		if i < GameState.inventory_items.size():
			var item: Dictionary = GameState.inventory_items[i]
			btn.text = "%s\n(%s) x%d" % [item["name"], item["slot"], int(item["qty"])]
			btn.pressed.connect(_on_slot_pressed.bind(i))
		else:
			btn.text = "[Boş Yuva]"
			btn.disabled = true
		bag_grid.add_child(btn)
	UIThemeHelper.apply_modal_theme(self)


func _on_slot_pressed(index: int) -> void:
	status_label.text = GameState.use_or_equip_item(index)


func _on_close_pressed() -> void:
	hide()
