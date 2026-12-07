class_name ItemData
extends Resource
## Silah, yoldaş zırhı, iksir, rün, üretim kristali ve aksesuar veri modeli.

enum ItemCategory {
	SUPPORT_WEAPON,
	COMPANION_ARMOR,
	POTION,
	RUNE,
	CRAFTING_CRYSTAL,
	ACCESSORY,
	COSMETIC_MOUNT
}

@export var item_id: String = ""
@export var display_name: String = ""
@export var category: ItemCategory = ItemCategory.SUPPORT_WEAPON
@export var rarity: ClassData.Rarity = ClassData.Rarity.COMMON
@export var grade_label: String = "A"
@export_multiline var description: String = ""
@export var gold_price: int = 0
@export var diamond_price: int = 0
@export var stackable: bool = false
@export var quantity: int = 1
