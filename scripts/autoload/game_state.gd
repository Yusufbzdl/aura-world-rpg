extends Node
## Merkezi oyun durumu, ekonomi, aktif sınıf/yoldaş ve zorunlu görev zinciri yöneticisi.

enum GameMode { SOLO, COOP, HUB }

signal currency_changed(gold: int, diamonds: int, star_dust: int)
signal class_changed(new_class: ClassData)
signal companion_updated(companion: CompanionData)
signal quest_completed(chapter: int, unlocked_system: String)
signal mode_changed(new_mode: GameMode)
signal scene_switch_requested(scene_path: String)
signal inventory_changed
signal teleport_requested(target_pos: Vector3)
signal egg_updated
signal combat_mode_changed(new_mode: int)

enum CompanionCombatMode { VANGUARD, SWARM, ARMOR_FUSION }

var current_mode: GameMode = GameMode.SOLO
var player_name: String = "Alperen_34"
var player_level: int = 1
var player_xp: int = 0
var xp_to_next: int = 100

## Ekonomi
var gold: int = 1250
var diamonds: int = 1050
var star_dust: int = 58

## Aktif Yoldaş ve Sınıf
var active_companion: CompanionData
var active_class: ClassData
var unlocked_systems: Dictionary = {
	"dungeon_finder": false,
	"alchemy_mining": false,
	"class_passive_tree": false,
	"sky_island_flight": false
}

## Hikâye ve Ana Görev Zinciri (Bölüm 1-6)
var mandatory_quests: Array[QuestData] = []
var story_intro_shown: bool = false

## Envanter & Ekipman (V2.0)
var equipped_slots: Dictionary = {
	"Silah": "Başlangıç Destek Asası",
	"Zırh": "Acemi Stratejist Cübbesi",
	"Tılsım": "Boş",
	"Yoldaş Eyeri": "Boş",
	"Rün 1": "Boş",
	"Rün 2": "Boş"
}
var inventory_items: Array[Dictionary] = [
	{"id": "moon_crystal", "name": "Ay Kristali", "slot": "Malzeme", "cp_bonus": 0, "qty": 10},
	{"id": "star_steel", "name": "Yıldız Çeliği", "slot": "Malzeme", "cp_bonus": 0, "qty": 4},
	{"id": "companion_treat", "name": "Yoldaş Ödül Maması", "slot": "Tüketim", "cp_bonus": 25, "qty": 3},
	{"id": "harmony_charm", "name": "Yoldaş Uyum Tılsımı", "slot": "Tılsım", "cp_bonus": 180, "qty": 1}
]

## GDD V1.0 — Aura Yumurtaları, Öz Çıkarımı & Unvan Rezonans Sistemi
var active_egg: AuraEggData
var spare_eggs: Array[AuraEggData] = []
var aura_essences: Dictionary = {
	"Yansıtma Özü": 1,
	"Çoğalma Özü": 1,
	"Kopyalama Özü": 0,
	"Mutasyon Çekirdeği": 0
}
var combat_mode: CompanionCombatMode = CompanionCombatMode.VANGUARD
var max_active_title_slots: int = 5 # Audit #1: Başlangıç 5, maks 15
var earned_titles: Array[Dictionary] = [
	{"id": "hatch_master", "name": "Kuluçka Çırağı", "cp_bonus": 180},
	{"id": "crystal_seeker", "name": "Kristal Avcısı", "cp_bonus": 220},
	{"id": "parry_adept", "name": "Rezonans Ustası", "cp_bonus": 260}
]
var active_titles: Array[String] = ["hatch_master"]


func _ready() -> void:
	_init_default_class()
	_init_mandatory_quests()
	_init_aura_eggs()


func _init_aura_eggs() -> void:
	active_egg = AuraEggData.new()
	active_egg.egg_name = "Çekirdek Bulut Yumurtası"
	active_egg.element = AuraEggData.AuraElement.WIND_CYAN
	active_egg.incubation_progress = 35.0
	active_egg.is_soul_bound = true

	var spare := AuraEggData.new()
	spare.egg_id = "spare_egg_01"
	spare.egg_name = "Kızıl Mutasyon Yumurtası"
	spare.element = AuraEggData.AuraElement.MUTATION_CRIMSON
	spare.incubation_progress = 20.0
	spare.is_soul_bound = false
	spare_eggs.append(spare)


func _init_default_class() -> void:
	var warrior := ClassData.new()
	warrior.class_id = "warrior"
	warrior.display_name = "Savaşçı"
	warrior.english_name = "Warrior"
	warrior.rarity = ClassData.Rarity.COMMON
	warrior.support_role_desc = "Düşman dikkatini üstüne çeker ve kalkan açar."
	warrior.active_skills = ["Kalkan Duvarı", "Alev Kalkanı", "Dikkat Çekme", "Savaş Narası"]
	active_class = warrior


func _init_mandatory_quests() -> void:
	var chapters := [
		{
			"chapter": 1,
			"id": "ch1_first_gear",
			"title": "Bölüm 1: Kül ve Örs",
			"speaker": "Demirci Usta",
			"lore": "Gökyüzü Mührü çatladığından beri Başkent Aura Kalesi'nin dışındaki ormanlar vahşi rün enerjisiyle doldu. Surların dışına çıkmadan önce Demirci Usta'nın senin ve yoldaşın için hazırladığı ilk ekipmanı teslim almalısın.",
			"obj": "Başkent Aura Kalesi'ndeki Demirci Usta'ya git; başlangıç destek silahını ve yoldaş uyum tılsımını al.",
			"rew": "Başlangıç Destek Kılıcı, Yoldaş Uyum Tılsımı, +150 Altın, +100 XP.",
			"sys": "blacksmith_workbench"
		},
		{
			"chapter": 2,
			"id": "ch2_first_dungeon",
			"title": "Bölüm 2: Fısıltı Mağarası",
			"speaker": "Zindan Rehberi Lyra",
			"lore": "Kalenin altındaki yeraltı rün damarlarını besleyen Fısıltı Mağarası'nda Kadim Taş Golem uyandı. Golem'in öfkesi kule kristallerini karartıyor; mağaraya girip onu durdurmalısın.",
			"obj": "Fısıltı Mağarası zindanına gir ve Kadim Taş Golem'i (Ancient Stone Golem) yen.",
			"rew": "Kadim Golem Yumurtası, +300 Altın, +250 XP ve zindan ustalığı.",
			"sys": "dungeon_finder"
		},
		{
			"chapter": 3,
			"id": "ch3_alchemy_crafting",
			"title": "Bölüm 3: Ay Kristali Simyası",
			"speaker": "Simyacı Elara",
			"lore": "Golem yenildi ancak Aura Yumurtan ile yoldaşının gerçek potansiyeline ulaşması için kıtanın doğal Ay Kristalleri gerekiyor. Simyacı Elara'nın tarifini kullanarak ilk Büyüme İksirini damıt.",
			"obj": "Açık dünyadan 10 Ay Kristali topla ve [C] Zanaat tezgahında Büyüme İksiri üret.",
			"rew": "Simya ustalığı, +200 Altın, +200 XP.",
			"sys": "alchemy_mining"
		},
		{
			"chapter": 4,
			"id": "ch4_class_awakening",
			"title": "Bölüm 4: Kader Sunağı",
			"speaker": "Arşivci Orin",
			"lore": "Yumurtandaki Aura Rezonansı artık kadim sınıfları uyandıracak kadar güçlü. Başkent Meydanı'ndaki Çağrı Sunağı'na bağlanarak gerçek savaşçı kimliğini uyandır.",
			"obj": "Üst menüden Çağrı Sunağı'nı aç ve ilk sınıf uyanış çağrısını gerçekleştir.",
			"rew": "Sınıf pasif uyumu, +250 Elmas, +250 XP.",
			"sys": "class_passive_tree"
		},
		{
			"chapter": 5,
			"id": "ch5_sky_seal",
			"title": "Bölüm 5: Gökyüzü Mührü",
			"speaker": "Nöbetçi Kaptan",
			"lore": "Dört element düğümü yeniden hizalandı! Başkent Aura Kalesi'nin kuzeyindeki Tapınak Kulesi'nde kilitli duran Gökyüzü Mührü'nü kırarak gökleri yoldaşına aç.",
			"obj": "Aura Kalesi kuzey kulesindeki Gökyüzü Mührü Kristali'ne ulaş (veya Harita [M] üzerinden mührü kır).",
			"rew": "B+ Uçuş/Binek kilidi, 'Gökyüzü Fatihi' unvanı, +500 Altın, +300 Elmas.",
			"sys": "sky_island_flight"
		},
		{
			"chapter": 6,
			"id": "ch6_aura_legend",
			"title": "Bölüm 6: Aura Kıtasının Efsanesi",
			"speaker": "Arşivci Orin",
			"lore": "Gökyüzü Mührü kırıldı, fakat Hiçlik fırtınasının son kalıntısı olan Elit Rün Golemleri kuzey sınırında hala tehdit oluşturuyor. Bir Elit Rün Golemi alt ederek kıtaya barışı getir!",
			"obj": "Açık dünyada en az 1 adet [Elit] Rün Golemi yenerek Aura Efsanesi ol.",
			"rew": "'Aura Efsanesi' (+600 CP) Mitik Unvanı, +1000 Altın, +500 Elmas.",
			"sys": "aura_legend_endgame"
		}
	]

	mandatory_quests.clear()
	for entry in chapters:
		var q := QuestData.new()
		q.chapter = entry["chapter"]
		q.quest_id = entry["id"]
		q.title = entry["title"]
		q.story_lore = entry["lore"]
		q.chapter_speaker = entry["speaker"]
		q.objective_desc = entry["obj"]
		q.reward_desc = entry["rew"]
		q.unlocked_system_key = entry["sys"]
		mandatory_quests.append(q)


func set_game_mode(mode: GameMode) -> void:
	current_mode = mode
	mode_changed.emit(mode)


func set_active_companion(companion: CompanionData) -> void:
	active_companion = companion
	companion_updated.emit(companion)


func set_active_class(new_class: ClassData) -> void:
	active_class = new_class
	class_changed.emit(new_class)


func grant_xp(amount: int) -> bool:
	player_xp += amount
	var leveled_up := false
	while player_xp >= xp_to_next:
		player_xp -= xp_to_next
		player_level += 1
		xp_to_next = int(xp_to_next * 1.4)
		if active_companion:
			active_companion.level = player_level
			active_companion.base_attack += 6
			active_companion.max_hp += 30
			active_companion.current_hp = active_companion.max_hp
		leveled_up = true
		SoundFX.play_level_up()
		NetworkManager.send_chat_message("Sistem", "SEVİYE ATLADINIZ! Yeni Seviye: %d (CP: %d)" % [player_level, get_total_combat_power()])
		if player_level >= 10:
			companion_updated.emit(active_companion)
	currency_changed.emit(gold, diamonds, star_dust)
	return leveled_up


func spend_gold(amount: int) -> bool:
	if gold < amount:
		return false
	gold -= amount
	currency_changed.emit(gold, diamonds, star_dust)
	return true


func spend_diamonds(amount: int) -> bool:
	if diamonds < amount:
		return false
	diamonds -= amount
	currency_changed.emit(gold, diamonds, star_dust)
	return true


func complete_quest_chapter(chapter: int) -> bool:
	if chapter > 1:
		var prev_done := false
		for pq in mandatory_quests:
			if pq.chapter == chapter - 1 and pq.is_completed:
				prev_done = true
				break
		if not prev_done:
			return false

	for q in mandatory_quests:
		if q.chapter == chapter and not q.is_completed:
			q.is_completed = true
			if not q.unlocked_system_key.is_empty():
				unlocked_systems[q.unlocked_system_key] = true
			_grant_chapter_rewards(chapter)
			quest_completed.emit(chapter, q.unlocked_system_key)
			SoundFX.play_level_up()
			var next_q := get_current_active_quest()
			if next_q:
				NetworkManager.send_chat_message("Hikâye", "Yeni Bölüm Açıldı -> %s: %s" % [next_q.title, next_q.objective_desc])
			else:
				NetworkManager.send_chat_message("Hikâye", "TEBRİKLER! Aura Kıtası'nın tüm ana hikâye bölümlerini tamamladınız!")
			return true
	return false


func _grant_chapter_rewards(chapter: int) -> void:
	match chapter:
		1:
			add_inventory_item("starter_support_sword", "Başlangıç Destek Kılıcı", "Silah", 140, 1)
			add_inventory_item("companion_charm", "Yoldaş Uyum Tılsımı", "Yoldaş Eyeri", 120, 1)
			gold += 150
			grant_xp(100)
		2:
			gold += 300
			grant_xp(250)
		3:
			gold += 200
			grant_xp(200)
		4:
			diamonds += 250
			grant_xp(250)
		5:
			gold += 500
			diamonds += 300
			grant_xp(400)
			unlock_title("sky_conqueror", "Gökyüzü Fatihi", 420)
		6:
			gold += 1000
			diamonds += 500
			grant_xp(600)
			unlock_title("aura_legend", "Aura Efsanesi", 600)
	currency_changed.emit(gold, diamonds, star_dust)


func unlock_title(title_id: String, title_name: String, cp_bonus: int) -> void:
	for t in earned_titles:
		if t["id"] == title_id:
			return
	earned_titles.append({"id": title_id, "name": title_name, "cp_bonus": cp_bonus})
	egg_updated.emit()


func get_current_active_quest() -> QuestData:
	for q in mandatory_quests:
		if not q.is_completed:
			return q
	return null


func get_equipped_count() -> int:
	var cnt := 0
	for slot_name in equipped_slots.keys():
		if equipped_slots[slot_name] != "Boş":
			cnt += 1
	return cnt


func has_set_bonus() -> bool:
	return get_equipped_count() >= 3


func get_attack_multiplier() -> float:
	return 1.15 if has_set_bonus() else 1.0


func get_total_combat_power() -> int:
	var companion_cp := active_companion.calculate_combat_power() if active_companion else 0
	var gear_cp := get_equipped_count() * 120 + (300 if has_set_bonus() else 0)
	var title_cp := 0
	for t in earned_titles:
		if t["id"] in active_titles:
			title_cp += int(t["cp_bonus"])
	var synth_mult := 1.0 + (float(active_egg.synthesis_tier - 1) * 0.25 if active_egg else 0.0)
	return int(((player_level * 250) + gear_cp + title_cp) * synth_mult) + companion_cp


func advance_egg_incubation(damage_dealt_or_taken: float) -> void:
	if active_egg == null:
		return
	var gain := clampf(damage_dealt_or_taken * 0.03, 0.5, 12.0)
	if active_egg.advance_incubation(gain):
		SoundFX.play_level_up()
		NetworkManager.send_chat_message("Sistem", "AURA YUMURTASI ÇATLADI! (%s — Sentez & Zırh Füzyonu güçlendi!)" % active_egg.egg_name)
	egg_updated.emit()


func extract_essence(essence_name: String, amount: int = 1) -> void:
	aura_essences[essence_name] = int(aura_essences.get(essence_name, 0)) + amount
	egg_updated.emit()


func inject_essence_into_egg(essence_name: String) -> String:
	if active_egg == null or int(aura_essences.get(essence_name, 0)) <= 0:
		return "Yetersiz %s!" % essence_name
	aura_essences[essence_name] = int(aura_essences[essence_name]) - 1
	active_egg.copied_passive = essence_name
	if essence_name == "Yansıtma Özü":
		active_egg.element = AuraEggData.AuraElement.HOLY_GOLD
	elif essence_name == "Çoğalma Özü":
		active_egg.element = AuraEggData.AuraElement.SPORE_EMERALD
	elif essence_name == "Mutasyon Çekirdeği":
		active_egg.element = AuraEggData.AuraElement.MUTATION_CRIMSON
	advance_egg_incubation(450.0)
	return "%s yumurtaya enjekte edildi! (Kuluçka +%%12)" % essence_name


func add_spare_egg(p_name: String = "Yabani Aura Yumurtası", p_elem: AuraEggData.AuraElement = AuraEggData.AuraElement.SPORE_EMERALD) -> void:
	var e := AuraEggData.new()
	e.egg_id = "egg_%d" % Time.get_ticks_msec()
	e.egg_name = p_name
	e.element = p_elem
	e.is_soul_bound = false
	spare_eggs.append(e)
	egg_updated.emit()


func synthesize_eggs() -> String:
	if active_egg == null or spare_eggs.is_empty():
		return "Sentez için en az 1 yedek yumurta gerekli!"
	spare_eggs.pop_back()
	active_egg.synthesis_tier += 1
	active_egg.egg_name = "Mutasyonlu Aura Yumurtası T%d" % active_egg.synthesis_tier
	SoundFX.play_level_up()
	egg_updated.emit()
	currency_changed.emit(gold, diamonds, star_dust)
	return "Sentez Başarılı! Yumurta Kademesi: T%d" % active_egg.synthesis_tier


func toggle_title_slot(title_id: String) -> String:
	if title_id in active_titles:
		active_titles.erase(title_id)
		currency_changed.emit(gold, diamonds, star_dust)
		return "Unvan pasif yuvadan çıkarıldı."
	if active_titles.size() >= max_active_title_slots:
		return "Aktif Rezonans Yuvası dolu! (Maks: %d)" % max_active_title_slots
	active_titles.append(title_id)
	currency_changed.emit(gold, diamonds, star_dust)
	return "Unvan aktif rezonans yuvasına takıldı!"


func set_combat_mode(new_mode: CompanionCombatMode) -> void:
	combat_mode = new_mode
	combat_mode_changed.emit(new_mode)


func add_inventory_item(item_id: String, item_name: String, slot: String, cp_bonus: int, qty: int = 1) -> void:
	for entry in inventory_items:
		if entry["id"] == item_id:
			entry["qty"] = int(entry["qty"]) + qty
			inventory_changed.emit()
			return
	inventory_items.append({"id": item_id, "name": item_name, "slot": slot, "cp_bonus": cp_bonus, "qty": qty})
	inventory_changed.emit()


func use_or_equip_item(index: int) -> String:
	if index < 0 or index >= inventory_items.size():
		return ""
	var item: Dictionary = inventory_items[index]
	var slot: String = item["slot"]
	if slot in equipped_slots:
		equipped_slots[slot] = item["name"]
		inventory_changed.emit()
		return "%s -> %s yuvasına kuşanıldı." % [item["name"], slot]
	elif item["id"] == "companion_treat" and active_companion:
		active_companion.bond_points += 25
		item["qty"] = int(item["qty"]) - 1
		if int(item["qty"]) <= 0:
			inventory_items.remove_at(index)
		companion_updated.emit(active_companion)
		inventory_changed.emit()
		return "Yoldaşa ödül maması verildi! (+25 Bağ Puanı)"
	elif item["id"] == "growth_potion":
		item["qty"] = int(item["qty"]) - 1
		if int(item["qty"]) <= 0:
			inventory_items.remove_at(index)
		grant_xp(120)
		inventory_changed.emit()
		return "Büyüme İksiri içildi! (+120 XP)"
	return "Malzeme: Üretim (Zanaat [C]) ekranında kullanılır."
