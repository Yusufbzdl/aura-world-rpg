class_name ElementalCombo
extends RefCounted
## Sınıf + Yoldaş Kombo Zinciri çözümleyicisi.
## Oyuncunun destek yetenekleri ile yoldaşın element saldırıları birleştiğinde yıkıcı alan etkileri doğar.

const COMBO_RECIPES := [
	{
		"support_tag": "water_vortex",
		"companion_element": CompanionData.Element.WIND,
		"combo_name": "Fırtına Patlaması",
		"damage_multiplier": 2.4,
		"aoe_radius": 6.5
	},
	{
		"support_tag": "flame_shield",
		"companion_element": CompanionData.Element.FIRE,
		"combo_name": "Süpernova Patlaması",
		"damage_multiplier": 2.8,
		"aoe_radius": 7.0
	},
	{
		"support_tag": "star_crystal",
		"companion_element": CompanionData.Element.CRYSTAL,
		"combo_name": "Kozmik Prizma Kırılması",
		"damage_multiplier": 3.2,
		"aoe_radius": 8.0
	}
]


static func evaluate_combo(support_tag: String, companion: CompanionData) -> Dictionary:
	if companion == null:
		return {}
	for recipe in COMBO_RECIPES:
		if recipe["support_tag"] == support_tag and recipe["companion_element"] == companion.element:
			var base_dmg: float = float(companion.base_attack) * float(recipe["damage_multiplier"])
			return {
				"triggered": true,
				"combo_name": recipe["combo_name"],
				"damage": int(base_dmg),
				"aoe_radius": recipe["aoe_radius"]
			}
	return {"triggered": false}
