extends Control
## Küresel Sıralama (F–SSS) & Çift Yönlü Dünya Pazarı (Auction House) arayüzü.

@onready var leaderboard_list: VBoxContainer = %LeaderboardList
@onready var market_list: VBoxContainer = %MarketList
@onready var status_label: Label = %MarketStatusLabel
@onready var search_input: LineEdit = %MarketSearchInput

var current_category: MarketLeaderboard.LeaderboardCategory = MarketLeaderboard.LeaderboardCategory.COMBAT_POWER
var current_filter: String = "All"


func _ready() -> void:
	_populate_leaderboard()
	_populate_market()


func _populate_leaderboard() -> void:
	for child in leaderboard_list.get_children():
		child.queue_free()

	var rows := MarketLeaderboard.get_sample_leaderboard(current_category)
	for entry in rows:
		var lbl := Label.new()
		lbl.text = "#%d  [%s]  %s (%s) — %s" % [
			entry["rank"],
			entry["grade"],
			entry["username"],
			entry["guild"],
			str(entry["score"])
		]
		leaderboard_list.add_child(lbl)


func _populate_market() -> void:
	for child in market_list.get_children():
		child.queue_free()

	var query := search_input.text.strip_edges().to_lower()
	var listings := MarketLeaderboard.get_sample_market_listings()

	for item in listings:
		if current_filter != "All" and item["category"] != current_filter:
			continue
		if not query.is_empty() and not str(item["name"]).to_lower().contains(query):
			continue

		var row := HBoxContainer.new()
		var info := Label.new()
		info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		info.text = "[%s] %s (%s) — %d %s" % [
			item["grade"], item["name"], item["category"], item["price"], item["currency"]
		]
		var buy_btn := Button.new()
		buy_btn.text = "SATIN AL"
		buy_btn.pressed.connect(_on_buy_item.bind(item))

		row.add_child(info)
		row.add_child(buy_btn)
		market_list.add_child(row)
	UIThemeHelper.apply_modal_theme(self)


func _on_buy_item(item: Dictionary) -> void:
	var ok := false
	if item["currency"] == "Altın":
		ok = GameState.spend_gold(int(item["price"]))
	else:
		ok = GameState.spend_diamonds(int(item["price"]))

	if ok:
		status_label.text = "Satın alındı: %s" % item["name"]
		NetworkManager.send_chat_message("Ticaret", "%s Dünya Pazarı'ndan satın alındı!" % item["name"])
	else:
		status_label.text = "Yetersiz %s (%d gerekli)!" % [item["currency"], int(item["price"])]


func _on_category_selected(index: int) -> void:
	current_category = index as MarketLeaderboard.LeaderboardCategory
	_populate_leaderboard()


func _on_filter_selected(filter_name: String) -> void:
	current_filter = filter_name
	_populate_market()


func _on_search_changed(_new_text: String) -> void:
	_populate_market()


func _on_close_pressed() -> void:
	hide()
