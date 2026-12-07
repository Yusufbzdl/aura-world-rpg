class_name CompanionData
extends Resource
## AURA EGG mobil uygulamasından aktarılan ruh yoldaşı veri modeli.

enum Grade { F, E, D, C, B, B_PLUS, A, S, SS, SSS }
enum Element { WIND, FIRE, WATER, CRYSTAL, ICE, LIGHTNING, VOID }

@export var companion_id: String = ""
@export var display_name: String = "Mavi Bulut-Civciv"
@export var species: String = "Bulut-Civciv"
@export var grade: Grade = Grade.A
@export var element: Element = Element.WIND
@export var level: int = 1
@export var bond_points: int = 0

## 5 Temel Nitelik (AURA EGG 10 günlük günlüğünden aktarılır)
@export_group("Temel Nitelikler")
@export var love: int = 10        # Sevgi
@export var intelligence: int = 12 # Zeka (yüksekse nadir maden/sandık işaretler)
@export var agility: int = 14     # Çeviklik (yüksekse keşif & hız bonusu)
@export var charisma: int = 10    # Karizma
@export var loyalty: int = 15     # Sadakat

@export_group("Savaş Değerleri")
@export var max_hp: int = 380
@export var current_hp: int = 380
@export var base_attack: int = 45
@export var critical_chance: float = 0.15


func get_grade_label() -> String:
	match grade:
		Grade.F: return "F"
		Grade.E: return "E"
		Grade.D: return "D"
		Grade.C: return "C"
		Grade.B: return "B"
		Grade.B_PLUS: return "B+"
		Grade.A: return "A"
		Grade.S: return "S"
		Grade.SS: return "SS"
		Grade.SSS: return "SSS"
	return "F"


func can_fly_or_mount() -> bool:
	## Bölüm 5 ödülü: B+ ve üzeri derecelerde tam uçuş/binek sürüşü
	return grade >= Grade.B_PLUS


func can_auto_mark_treasures() -> bool:
	## Zeka ve Çeviklik nitelikleri yüksekse nadir maden damarlarını ve gizli sandıkları işaretler
	return intelligence >= 15 and agility >= 15


func calculate_combat_power() -> int:
	var stat_sum := love + intelligence + agility + charisma + loyalty
	var grade_multiplier := 1.0 + (float(grade) * 0.25)
	return int((max_hp * 0.5 + base_attack * 4 + stat_sum * 10 + bond_points * 2) * grade_multiplier)
