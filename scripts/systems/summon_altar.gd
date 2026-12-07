class_name SummonAltar
extends RefCounted
## Sınıf Seçimi & Çağrı Sunağı (Rastgele Nadir Sınıflar) motoru.
## Oranlar: Temel (%76), Nadir (%18), Destansı (%5), Mistik (%1)

const SINGLE_COST_GOLD: int = 100
const TEN_COST_DIAMONDS: int = 1000

const CLASS_POOL := {
	ClassData.Rarity.COMMON: [
		{"id": "warrior", "tr": "Savaşçı", "en": "Warrior", "role": "Düşman dikkatini üstüne çeker ve kalkan açar.", "skills": ["Kalkan Duvarı", "Alev Kalkanı", "Dikkat Çekme", "Savaş Narası"]},
		{"id": "archer", "tr": "Okçu", "en": "Archer", "role": "Uzaktan işaret atışıyla yoldaşın kritik şansını artırır.", "skills": ["İşaret Atışı", "Rüzgar Oku", "Kritik Odak", "Yağmur Yaylımı"]},
		{"id": "mage", "tr": "Büyücü", "en": "Mage", "role": "Alan kontrolü ve element kalkanı sağlar.", "skills": ["Element Kalkanı", "Buz Halkası", "Su Girdabı", "Mana Akışı"]},
		{"id": "assassin", "tr": "Suikastçı", "en": "Assassin", "role": "Düşman zırhını kırarak yoldaşa açık alan yaratır.", "skills": ["Zırh Kırma", "Gölge Adımı", "Zehirli Bıçak", "Ölümcül Açık"]}
	],
	ClassData.Rarity.RARE: [
		{"id": "runesmith", "tr": "Rün Demircisi", "en": "Runesmith", "role": "Savaş ortasında yoldaşın saldırılarına geçici element büyüsü işler.", "skills": ["Ateş Rünü", "Buz Rünü", "Örs Darbesi", "Rün Kalkanı"]},
		{"id": "wind_bard", "tr": "Rüzgar Ozanı", "en": "Wind Bard", "role": "Çaldığı melodilerle yoldaşın saldırı hızını ve enerjisini doldurur.", "skills": ["Hız Melodisi", "Enerji Akoru", "Fırtına Notaları", "Koro Kalkanı"]},
		{"id": "shadow_hunter", "tr": "Gölge Avcısı", "en": "Shadow Hunter", "role": "Hedefi işaretleyip yoldaşın gölge takip hasarını artırır.", "skills": ["Gölge İzi", "Karanlık Tuzak", "Avcı İşareti", "Gece Perdesi"]}
	],
	ClassData.Rarity.EPIC: [
		{"id": "time_keeper", "tr": "Zaman Bekçisi", "en": "Time Keeper", "role": "Düşmanları yavaşlatır ve yoldaşın yetenek bekleme sürelerini sıfırlar.", "skills": ["Zaman Yavaşlatma", "Bekleme Sıfırlama", "Kronos Mührü", "Zaman Kayması"]},
		{"id": "spirit_shaman", "tr": "Ruh Şamanı", "en": "Spirit Shaman", "role": "Yoldaşla can havuzunu birleştirip ölümcül darbeleri paylaşır.", "skills": ["Ruh Bağı", "Can Paylaşımı", "Totem Koruması", "Ataların Çağrısı"]},
		{"id": "dragon_knight", "tr": "Ejder Şövalyesi", "en": "Dragon Knight", "role": "Yoldaşa ejder aurası ve ağır zırh delme desteği verir.", "skills": ["Ejder Aurası", "Pullu Kalkan", "Zırh Delen Mızrak", "Ejder Kükremesi"]}
	],
	ClassData.Rarity.MYTHIC: [
		{"id": "star_architect", "tr": "Yıldız Mimarı", "en": "Star Architect", "role": "Savaş alanına enerji kristalleri ve destek kuleleri inşa ederek yoldaşını durdurulamaz bir güce ulaştırır.", "skills": ["Enerji Kristali", "Destek Kulesi", "Yıldız Kalkanı", "Galaktik Rezonans"]},
		{"id": "void_sovereign", "tr": "Hiçlik Hükümdarı", "en": "Void Sovereign", "role": "Hiçlik yarıkları açarak düşman savunmasını sıfırlar ve yoldaş kombolarını katlar.", "skills": ["Hiçlik Yarığı", "Savunma Sıfırlama", "Karanlık Çekim", "Hiçlik Çöküşü"]}
	]
}


static func roll_single() -> ClassData:
	var roll := randf() * 100.0
	var rarity: ClassData.Rarity
	if roll < 1.0:
		rarity = ClassData.Rarity.MYTHIC      # %1
	elif roll < 6.0:
		rarity = ClassData.Rarity.EPIC        # %5
	elif roll < 24.0:
		rarity = ClassData.Rarity.RARE        # %18
	else:
		rarity = ClassData.Rarity.COMMON      # %76

	var candidates: Array = CLASS_POOL[rarity]
	var chosen: Dictionary = candidates[randi() % candidates.size()]

	var cls := ClassData.new()
	cls.class_id = chosen["id"]
	cls.display_name = chosen["tr"]
	cls.english_name = chosen["en"]
	cls.rarity = rarity
	cls.support_role_desc = chosen["role"]
	var skills: Array[String] = []
	for s in chosen.get("skills", []):
		skills.append(str(s))
	cls.active_skills = skills
	return cls


static func summon_once() -> ClassData:
	if not GameState.spend_gold(SINGLE_COST_GOLD):
		return null
	var result := roll_single()
	GameState.set_active_class(result)
	GameState.complete_quest_chapter(4)
	return result


static func summon_ten() -> Array[ClassData]:
	var results: Array[ClassData] = []
	if not GameState.spend_diamonds(TEN_COST_DIAMONDS):
		return results
	for i in 10:
		results.append(roll_single())
	# En nadir sınıfı otomatik aktif et
	var best: ClassData = results[0]
	for cls in results:
		if cls.rarity > best.rarity:
			best = cls
	GameState.set_active_class(best)
	GameState.complete_quest_chapter(4)
	return results
