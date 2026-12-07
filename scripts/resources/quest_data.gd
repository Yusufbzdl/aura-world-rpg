class_name QuestData
extends Resource
## Zorunlu Başlangıç Görev Zinciri (Bölüm 1-5) veri modeli.

@export var chapter: int = 1
@export var quest_id: String = ""
@export var title: String = ""
@export_multiline var objective_desc: String = ""
@export_multiline var reward_desc: String = ""
@export var is_completed: bool = false
@export var unlocked_system_key: String = ""
