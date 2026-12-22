class_name QuestData
extends Resource
## Hikâye ve Ana Görev Zinciri (Bölüm 1-6) veri modeli.

@export var chapter: int = 1
@export var quest_id: String = ""
@export var title: String = ""
@export_multiline var story_lore: String = ""
@export var chapter_speaker: String = ""
@export_multiline var objective_desc: String = ""
@export_multiline var reward_desc: String = ""
@export var is_completed: bool = false
@export var unlocked_system_key: String = ""
