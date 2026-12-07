class_name MarketLeaderboard
extends RefCounted
## 4 Kategorili Küresel Sıralama Sistemi & Çift Yönlü Dünya Pazarı veri yapısı.

enum LeaderboardCategory {
	COMBAT_POWER,     # Toplam Savaş Gücü (CP)
	LEVEL_DUNGEON,    # Seviye & Zindan Katı
	WEEKLY_SPEEDRUN,  # Haftalık Zindan Hız Rekoru
	COMPANION_BOND    # Yoldaş Bağ Puanı
}


static func get_sample_leaderboard(category: LeaderboardCategory) -> Array[Dictionary]:
	match category:
		LeaderboardCategory.COMBAT_POWER:
			return [
				{"rank": 1, "username": "Alperen_34", "guild": "GÖKTÜRK", "grade": "SSS", "score": 14850230},
				{"rank": 2, "username": "Yaren_T", "guild": "NEBULA", "grade": "SS", "score": 13920400},
				{"rank": 3, "username": "BarışÖz", "guild": "ANADOLU", "grade": "S", "score": 13100750},
				{"rank": 4, "username": "MerveYılmaz", "guild": "AVCI", "grade": "A", "score": 12500100},
				{"rank": 5, "username": "Sinaaa", "guild": "KAAN", "grade": "A", "score": 12050450}
			]
		_:
			return [
				{"rank": 1, "username": GameState.player_name, "guild": "AURA", "grade": "A", "score": GameState.get_total_combat_power()}
			]


static func get_sample_market_listings() -> Array[Dictionary]:
	return [
		{"name": "Kozmik Savaşçı Kılıcı", "grade": "SSS", "category": "Weapon", "currency": "Elmas", "price": 1200},
		{"name": "Kadim Enerji İksiri x10", "grade": "S", "category": "Potions", "currency": "Altın", "price": 45000},
		{"name": "Astral Yıldız Kristali", "grade": "A", "category": "Crafting Crystals", "currency": "Elmas", "price": 350},
		{"name": "Yıldırım Muhafız Zırhı", "grade": "S", "category": "Armor", "currency": "Elmas", "price": 950},
		{"name": "Ejderha Nefesi Rünü", "grade": "SS", "category": "Accessories", "currency": "Altın", "price": 12000}
	]
