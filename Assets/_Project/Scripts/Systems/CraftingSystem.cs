using System.Collections.Generic;
using AuraWorld.Core;
using AuraWorld.Data;

namespace AuraWorld.Systems
{
    /// <summary>
    /// KABUK YEMİNİ 5 Meslek Sistemi (PDF Sayfa 8):
    /// Demircilik, Simyacılık, Aşçılık (yoldaş maması & Kabuk Cilası), Balıkçılık, Madencilik.
    /// Irk bonusları: Filiz (+%5 toplayıcılık), Korlu (+%5 demircilik), Medli (+%5 balıkçılık).
    /// </summary>
    public static class CraftingSystem
    {
        public static readonly IReadOnlyList<CraftingRecipe> Recipes = new List<CraftingRecipe>
        {
            new CraftingRecipe("kabuk_cilasi", "Kabuk Cilası (+5 Emek)", "Simyacılık", "Takviye", "moon_crystal", "Ay Kristali", 3, 0),
            new CraftingRecipe("growth_potion", "Büyüme İksiri (+120 XP)", "Simyacılık", "Tüketim", "moon_crystal", "Ay Kristali", 5, 0, questChapterTrigger: 3),
            new CraftingRecipe("ancient_energy_potion", "Şifa & Mana İksiri", "Simyacılık", "Tüketim", "kok_mantari", "Kök Mantarı", 2, 0),
            new CraftingRecipe("companion_treat", "Yoldaş Ödül Maması", "Aşçılık", "Tüketim", "ay_yosunu", "Ay Yosunu", 2, 0),
            new CraftingRecipe("isi_tasi", "Isı Taşı (-%10 Süre)", "Madencilik", "Takviye", "star_steel", "Yıldız Çeliği", 2, 0),
            new CraftingRecipe("star_sword", "Kıyı Çeliği Kılıcı", "Demircilik", "Silah", "star_steel", "Yıldız Çeliği", 3, 210),
            new CraftingRecipe("crystal_saddle", "Kabuk Örgü Eyer", "Demircilik", "Yoldaş Eyeri", "moon_crystal", "Ay Kristali", 5, 180),
            new CraftingRecipe("wind_rune", "Yel Rezonans Rünü", "Demircilik", "Rün 1", "star_steel", "Yıldız Çeliği", 2, 160)
        };

        public static bool CanCraft(GameState state, CraftingRecipe recipe)
        {
            if (state == null || recipe == null) return false;
            return state.GetItemQuantity(recipe.requiredItemId) >= recipe.requiredQuantity;
        }

        public static bool TryCraft(GameState state, CraftingRecipe recipe, out string message)
        {
            if (!CanCraft(state, recipe))
            {
                int have = state != null && recipe != null ? state.GetItemQuantity(recipe.requiredItemId) : 0;
                int need = recipe != null ? recipe.requiredQuantity : 0;
                string reqName = recipe != null ? recipe.requiredItemName : "malzeme";
                message = $"Yetersiz malzeme: {have}/{need} {reqName}.";
                return false;
            }

            if (!state.ConsumeInventoryItem(recipe.requiredItemId, recipe.requiredQuantity))
            {
                message = "Malzeme tüketilemedi.";
                return false;
            }

            state.AddInventoryItem(recipe.id, recipe.name, recipe.slot, recipe.cpBonus, 1);
            if (recipe.questChapterTrigger > 0)
            {
                state.CompleteQuestChapter(recipe.questChapterTrigger);
            }

            message = $"[{recipe.category}] {recipe.name} üretildi ve çantaya eklendi!";
            return true;
        }
    }
}
