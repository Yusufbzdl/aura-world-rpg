extends Node
## AURA EGG Mobil Hesap Köprüsü.
## Mobil uygulamadaki 10 günlük günlükten doğan canlıyı PC istemcisine aktarır.

signal account_linked(account_id: String, companion: CompanionData)
signal sync_failed(reason: String)

var linked_account_id: String = ""
var is_authenticated: bool = false


func link_mobile_account(account_id: String, auth_token: String = "") -> void:
	## TODO: Gerçek HTTP/WebSocket API entegrasyonu buraya bağlanacak.
	## Şimdilik spesifikasyondaki örnek canlıyı (A Seviyesi Mavi Bulut-Civciv) üretir.
	if account_id.strip_edges().is_empty():
		sync_failed.emit("Geçersiz AURA EGG hesap kimliği.")
		return

	linked_account_id = account_id.strip_edges()
	is_authenticated = true

	var companion := _create_companion_from_payload({
		"companion_id": "aura_egg_001",
		"display_name": "Mavi Bulut-Civciv",
		"species": "Bulut-Civciv",
		"grade": CompanionData.Grade.A,
		"element": CompanionData.Element.WIND,
		"level": 12,
		"bond_points": 320,
		"love": 18,
		"intelligence": 16,
		"agility": 20,
		"charisma": 15,
		"loyalty": 22,
		"max_hp": 380,
		"base_attack": 62
	})

	GameState.set_active_companion(companion)
	account_linked.emit(linked_account_id, companion)


func _create_companion_from_payload(data: Dictionary) -> CompanionData:
	var c := CompanionData.new()
	c.companion_id = data.get("companion_id", "unknown")
	c.display_name = data.get("display_name", "Mavi Bulut-Civciv")
	c.species = data.get("species", "Bulut-Civciv")
	c.grade = data.get("grade", CompanionData.Grade.A)
	c.element = data.get("element", CompanionData.Element.WIND)
	c.level = data.get("level", 1)
	c.bond_points = data.get("bond_points", 0)
	c.love = data.get("love", 10)
	c.intelligence = data.get("intelligence", 10)
	c.agility = data.get("agility", 10)
	c.charisma = data.get("charisma", 10)
	c.loyalty = data.get("loyalty", 10)
	c.max_hp = data.get("max_hp", 300)
	c.current_hp = c.max_hp
	c.base_attack = data.get("base_attack", 40)
	return c
