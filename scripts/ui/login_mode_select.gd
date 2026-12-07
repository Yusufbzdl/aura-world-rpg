extends Control
## AURA EGG Hesap Bağlantısı ve Giriş Modu Seçimi (Solo / Co-op / Hub).

signal enter_world_requested

@onready var account_input: LineEdit = %AccountIdInput
@onready var status_label: Label = %CompanionStatusLabel
@onready var coop_address_input: LineEdit = %CoopAddressInput


func _ready() -> void:
	AuraEggBridge.account_linked.connect(_on_account_linked)
	AuraEggBridge.sync_failed.connect(_on_sync_failed)


func _on_link_button_pressed() -> void:
	AuraEggBridge.link_mobile_account(account_input.text)


func _on_account_linked(_account_id: String, companion: CompanionData) -> void:
	status_label.text = "Bağlandı: %s (%s Seviyesi %s) — CP: %d" % [
		companion.display_name,
		companion.get_grade_label(),
		companion.species,
		companion.calculate_combat_power()
	]


func _on_sync_failed(reason: String) -> void:
	status_label.text = "Hata: " + reason


func _ensure_linked() -> void:
	if not AuraEggBridge.is_authenticated:
		AuraEggBridge.link_mobile_account("AURA_DEMO_USER")


func _on_solo_button_pressed() -> void:
	_ensure_linked()
	NetworkManager.start_solo()
	enter_world_requested.emit()


func _on_coop_button_pressed() -> void:
	_ensure_linked()
	var err := NetworkManager.host_coop_party()
	if err != OK:
		status_label.text = "Co-op sunucusu başlatılamadı (Hata kodu: %d)." % err
		return
	enter_world_requested.emit()


func _on_coop_join_button_pressed() -> void:
	_ensure_linked()
	var addr := coop_address_input.text.strip_edges()
	if addr.is_empty():
		addr = "127.0.0.1"
	var err := NetworkManager.join_coop_party(addr)
	if err != OK:
		status_label.text = "Co-op odasına bağlanılamadı (%s, Hata: %d)." % [addr, err]
		return
	enter_world_requested.emit()


func _on_hub_button_pressed() -> void:
	_ensure_linked()
	NetworkManager.connect_hub_server()
	enter_world_requested.emit()
