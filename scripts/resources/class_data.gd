class_name ClassData
extends Resource
## Oyuncunun saha stratejisti destek rolünü tanımlayan sınıf veri modeli.

enum Rarity { COMMON, RARE, EPIC, MYTHIC }

@export var class_id: String = ""
@export var display_name: String = "Savaşçı"
@export var english_name: String = "Warrior"
@export var rarity: Rarity = Rarity.COMMON
@export_multiline var support_role_desc: String = "Düşman dikkatini üstüne çeker ve kalkan açar."
@export var active_skills: Array[String] = [
	"Kalkan Duvarı",
	"Alev Kalkanı",
	"Dikkat Çekme",
	"Savaş Narası"
]
@export var passive_unlocked: bool = false
@export var fourth_skill_unlocked: bool = false


func get_rarity_label() -> String:
	match rarity:
		Rarity.COMMON: return "Temel"
		Rarity.RARE: return "Nadir"
		Rarity.EPIC: return "Destansı"
		Rarity.MYTHIC: return "Mistik"
	return "Temel"


func get_rarity_color() -> Color:
	match rarity:
		Rarity.COMMON: return Color(0.65, 0.72, 0.80)
		Rarity.RARE: return Color(0.25, 0.65, 1.0)
		Rarity.EPIC: return Color(0.72, 0.35, 0.95)
		Rarity.MYTHIC: return Color(1.0, 0.78, 0.22)
	return Color.WHITE
