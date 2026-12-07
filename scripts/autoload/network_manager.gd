extends Node
## Tek, Co-op (2-4 Kişi) ve Açık Dünya Sunucusu (Hub) ağ yöneticisi.

signal connection_established(mode: int)
signal party_updated(members: Array[String])
signal chat_message_received(channel: String, sender: String, message: String)

const DEFAULT_PORT: int = 7777
const MAX_COOP_PLAYERS: int = 4

var peer: ENetMultiplayerPeer
var current_party_code: String = ""
var party_members: Array[String] = []


func start_solo() -> void:
	_disconnect_existing()
	GameState.set_game_mode(GameState.GameMode.SOLO)
	connection_established.emit(GameState.GameMode.SOLO)


func host_coop_party() -> Error:
	_disconnect_existing()
	peer = ENetMultiplayerPeer.new()
	var err := peer.create_server(DEFAULT_PORT, MAX_COOP_PLAYERS)
	if err != OK:
		return err
	multiplayer.multiplayer_peer = peer
	current_party_code = "AURA-%04d" % (randi() % 9000 + 1000)
	party_members = [GameState.player_name]
	GameState.set_game_mode(GameState.GameMode.COOP)
	connection_established.emit(GameState.GameMode.COOP)
	party_updated.emit(party_members)
	return OK


func join_coop_party(address: String = "127.0.0.1", port: int = DEFAULT_PORT) -> Error:
	_disconnect_existing()
	peer = ENetMultiplayerPeer.new()
	var err := peer.create_client(address, port)
	if err != OK:
		return err
	multiplayer.multiplayer_peer = peer
	GameState.set_game_mode(GameState.GameMode.COOP)
	connection_established.emit(GameState.GameMode.COOP)
	return OK


func connect_hub_server(address: String = "127.0.0.1", port: int = DEFAULT_PORT) -> void:
	## Açık Dünya Sunucusu (Başkent Aura Kalesi / Dünya Pazarı Meydanı) bağlantısı
	_disconnect_existing()
	GameState.set_game_mode(GameState.GameMode.HUB)
	connection_established.emit(GameState.GameMode.HUB)


func send_chat_message(channel: String, message: String) -> void:
	if message.strip_edges().is_empty():
		return
	chat_message_received.emit(channel, GameState.player_name, message)


func _disconnect_existing() -> void:
	if multiplayer.multiplayer_peer:
		multiplayer.multiplayer_peer = null
	peer = null
