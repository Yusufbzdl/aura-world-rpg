class_name AuraEggData
extends Resource
## GDD V1.0 — Aura Yumurtası veri modeli (Öz enjeksiyonu, kuluçka evrimi ve sentez).

enum AuraElement { HOLY_GOLD, SPORE_EMERALD, UNDEAD_PURPLE, MUTATION_CRIMSON, WIND_CYAN }

@export var egg_id: String = "soul_egg_01"
@export var egg_name: String = "Çekirdek Aura Yumurtası"
@export var element: AuraElement = AuraElement.WIND_CYAN
@export var incubation_progress: float = 15.0 # 0.0 - 100.0
@export var synthesis_tier: int = 1
@export var is_soul_bound: bool = true # Audit #5: Asla kaybolmaz
@export var is_hatched: bool = false
@export var copied_passive: String = "Henüz kopyalanmadı"


func get_element_color() -> Color:
	match element:
		AuraElement.HOLY_GOLD: return Color(1.0, 0.84, 0.22)
		AuraElement.SPORE_EMERALD: return Color(0.18, 0.92, 0.45)
		AuraElement.UNDEAD_PURPLE: return Color(0.68, 0.25, 0.95)
		AuraElement.MUTATION_CRIMSON: return Color(1.0, 0.28, 0.14)
		_: return Color(0.22, 0.85, 1.0)


func get_element_label() -> String:
	match element:
		AuraElement.HOLY_GOLD: return "Kutsal Altın"
		AuraElement.SPORE_EMERALD: return "Biyoluminesan Spor"
		AuraElement.UNDEAD_PURPLE: return "Ölümsüz Mor"
		AuraElement.MUTATION_CRIMSON: return "Patlayıcı Kızıl"
		_: return "Gök Rüzgarı"


func advance_incubation(amount: float) -> bool:
	if is_hatched:
		return false
	incubation_progress = minf(100.0, incubation_progress + amount)
	if incubation_progress >= 100.0:
		is_hatched = true
		return true
	return false
