using System.Collections.Generic;
using AuraWorld.Data;

namespace AuraWorld.Systems
{
    public readonly struct ElementalComboResult
    {
        public readonly bool Triggered;
        public readonly string ComboName;
        public readonly int Damage;
        public readonly float AoeRadius;

        public ElementalComboResult(bool triggered, string comboName = "", int damage = 0, float aoeRadius = 0f)
        {
            Triggered = triggered;
            ComboName = comboName;
            Damage = damage;
            AoeRadius = aoeRadius;
        }
    }

    public static class ElementalComboSystem
    {
        private readonly struct ComboRecipe
        {
            public readonly string SupportTag;
            public readonly CompanionElement CompanionElement;
            public readonly string ComboName;
            public readonly float DamageMultiplier;
            public readonly float AoeRadius;

            public ComboRecipe(string tag, CompanionElement elem, string name, float mult, float radius)
            {
                SupportTag = tag;
                CompanionElement = elem;
                ComboName = name;
                DamageMultiplier = mult;
                AoeRadius = radius;
            }
        }

        private static readonly List<ComboRecipe> Recipes = new List<ComboRecipe>
        {
            new ComboRecipe("water_vortex", CompanionElement.Wind, "Fırtına Patlaması", 2.4f, 6.5f),
            new ComboRecipe("flame_shield", CompanionElement.Fire, "Süpernova Patlaması", 2.8f, 7.0f),
            new ComboRecipe("star_crystal", CompanionElement.Crystal, "Kozmik Prizma Kırılması", 3.2f, 8.0f)
        };

        public static ElementalComboResult Evaluate(string supportTag, CompanionData companion)
        {
            if (companion == null || string.IsNullOrEmpty(supportTag))
                return new ElementalComboResult(false);

            foreach (var r in Recipes)
            {
                if (r.SupportTag == supportTag && r.CompanionElement == companion.element)
                {
                    int dmg = (int)(companion.baseAttack * r.DamageMultiplier);
                    return new ElementalComboResult(true, r.ComboName, dmg, r.AoeRadius);
                }
            }

            return new ElementalComboResult(false);
        }
    }
}
