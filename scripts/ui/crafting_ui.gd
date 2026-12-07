extends Control
## Zanaat & Simya Tezgahı (V2.0 — Kısayol: C).

const RECIPES := [
	{"id": "growth_potion", "name": "Büyüme İksiri", "cat": "İksirler", "slot": "Tüketim", "req_id": "moon_crystal", "req_name": "Ay Kristali", "req_qty": 10, "cp": 50, "quest_ch": 3},
	{"id": "star_sword", "name": "Yıldız Çeliği Destek Kılıcı", "cat": "Destek Silahları", "slot": "Silah", "req_id": "star_steel", "req_name": "Yıldız Çeliği", "req_qty": 3, "cp": 250, "quest_ch": 0},
	{"id": "crystal_saddle", "name": "Kristal Yoldaş Eyeri", "cat": "Yoldaş Zırhları", "slot": "Yoldaş Eyeri", "req_id": "moon_crystal", "req_name": "Ay Kristali", "req_qty": 5, "cp": 200, "quest_ch": 0},
	{"id": "wind_rune", "name": "Rüzgar Rezonans Rünü", "cat": "Rünler", "slot": "Rün 1", "req_id": "star_steel", "req_name": "Yıldız Çeliği", "req_qty": 2, "cp": 180, "quest_ch": 0}
]

@onready var recipe_list: VBoxContainer = %RecipeList
@onready var status_label: Label = %CraftStatusLabel


func _ready() -> void:
	GameState.inventory_changed.connect(_populate)
	_populate()


func _populate() -> void:
	for c in recipe_list.get_children():
		c.queue_free()

	for rec in RECIPES:
		var have_qty := _get_item_qty(rec["req_id"])
		var row := HBoxContainer.new()
		var lbl := Label.new()
		lbl.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		lbl.text = "[%s] %s — Gereken: %d/%d %s" % [
			rec["cat"], rec["name"], have_qty, rec["req_qty"], rec["req_name"]
		]
		var btn := Button.new()
		btn.text = "ÜRET"
		btn.disabled = have_qty < int(rec["req_qty"])
		btn.pressed.connect(_on_craft_pressed.bind(rec))

		row.add_child(lbl)
		row.add_child(btn)
		recipe_list.add_child(row)
	UIThemeHelper.apply_modal_theme(self)


func _get_item_qty(item_id: String) -> int:
	for item in GameState.inventory_items:
		if item["id"] == item_id:
			return int(item["qty"])
	return 0


func _on_craft_pressed(rec: Dictionary) -> void:
	for i in GameState.inventory_items.size():
		if GameState.inventory_items[i]["id"] == rec["req_id"]:
			var rem := int(GameState.inventory_items[i]["qty"]) - int(rec["req_qty"])
			if rem <= 0:
				GameState.inventory_items.remove_at(i)
			else:
				GameState.inventory_items[i]["qty"] = rem
			break

	GameState.add_inventory_item(rec["id"], rec["name"], rec["slot"], int(rec["cp"]), 1)
	status_label.text = "%s üretildi ve envantere eklendi!" % rec["name"]
	if int(rec["quest_ch"]) == 3:
		if GameState.complete_quest_chapter(3):
			NetworkManager.send_chat_message("Sistem", "Bölüm 3 Tamamlandı! İlk Büyüme İksiri üretildi.")


func _on_close_pressed() -> void:
	hide()
