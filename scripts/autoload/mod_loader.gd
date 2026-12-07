extends Node
## Açık Kaynak Modlama & İsteğe Bağlı Yerel Yapay Zeka (Ollama/Whisper) Sesli Komut Yöneticisi.

signal mod_loaded(mod_id: String, metadata: Dictionary)
signal voice_command_parsed(command_text: String, intent: String)

const MODS_DIR := "user://mods"
var loaded_mods: Dictionary = {}
var local_ai_enabled: bool = false
var ollama_endpoint: String = "http://127.0.0.1:11434/api/generate"


func _ready() -> void:
	_scan_mods()


func _scan_mods() -> void:
	if not DirAccess.dir_exists_absolute(MODS_DIR):
		DirAccess.make_dir_recursive_absolute(MODS_DIR)
		return

	var dir := DirAccess.open(MODS_DIR)
	if dir == null:
		return

	dir.list_dir_begin()
	var file_name := dir.get_next()
	while file_name != "":
		if dir.current_is_dir() and not file_name.begins_with("."):
			var manifest_path := "%s/%s/mod.json" % [MODS_DIR, file_name]
			if FileAccess.file_exists(manifest_path):
				_load_mod_manifest(file_name, manifest_path)
		file_name = dir.get_next()
	dir.list_dir_end()


func _load_mod_manifest(mod_id: String, manifest_path: String) -> void:
	var file := FileAccess.open(manifest_path, FileAccess.READ)
	if file == null:
		return
	var parsed = JSON.parse_string(file.get_as_text())
	if parsed is Dictionary:
		loaded_mods[mod_id] = parsed
		mod_loaded.emit(mod_id, parsed)


func dispatch_voice_command(transcript: String) -> void:
	## İsteğe bağlı Whisper -> Ollama sesli komut köprüsü için kanca
	if not local_ai_enabled:
		return
	var lower := transcript.to_lower()
	var intent := "unknown"
	if "saldır" in lower or "attack" in lower:
		intent = "companion_attack"
	elif "koru" in lower or "kalkan" in lower:
		intent = "companion_defend"
	elif "kombo" in lower:
		intent = "trigger_combo"
	voice_command_parsed.emit(transcript, intent)
