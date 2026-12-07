extends Control
## Sınıf Seçimi & Çağrı Sunağı (Rastgele Nadir Sınıflar) arayüzü.

@onready var currency_label: Label = %AltarCurrencyLabel
@onready var active_class_label: Label = %ActiveClassLabel
@onready var results_list: RichTextLabel = %SummonResultsLog
@onready var rates_panel: PanelContainer = %RatesPanel


func _ready() -> void:
	GameState.currency_changed.connect(_on_currency_changed)
	GameState.class_changed.connect(_on_class_changed)
	_refresh()
	UIThemeHelper.apply_modal_theme(self)


func _refresh() -> void:
	currency_label.text = "Elmas: %d  |  Altın: %d  |  Yıldız Tozu: %d" % [
		GameState.diamonds, GameState.gold, GameState.star_dust
	]
	if GameState.active_class:
		active_class_label.text = "Aktif Sınıf: %s (%s) — %s" % [
			GameState.active_class.display_name,
			GameState.active_class.get_rarity_label(),
			GameState.active_class.support_role_desc
		]


func _on_currency_changed(_g: int, _d: int, _s: int) -> void:
	_refresh()


func _on_class_changed(_cls: ClassData) -> void:
	_refresh()


func _on_summon_1x_pressed() -> void:
	var cls := SummonAltar.summon_once()
	if cls == null:
		results_list.append_text("[color=red]Yetersiz Altın! (100 Altın gerekli)[/color]\n")
		return
	var hex := cls.get_rarity_color().to_html(false)
	results_list.append_text("[color=#%s]Tekli Çağrı: %s (%s)[/color] — %s\n" % [
		hex, cls.display_name, cls.get_rarity_label(), cls.support_role_desc
	])


func _on_summon_10x_pressed() -> void:
	var results := SummonAltar.summon_ten()
	if results.is_empty():
		results_list.append_text("[color=red]Yetersiz Elmas! (1000 Elmas gerekli)[/color]\n")
		return
	results_list.append_text("[b]--- 10'lu Çağrı Sonuçları ---[/b]\n")
	for cls in results:
		var hex := cls.get_rarity_color().to_html(false)
		results_list.append_text("• [color=#%s]%s (%s)[/color]\n" % [
			hex, cls.display_name, cls.get_rarity_label()
		])


func _on_rates_button_pressed() -> void:
	rates_panel.visible = not rates_panel.visible


func _on_close_button_pressed() -> void:
	hide()
