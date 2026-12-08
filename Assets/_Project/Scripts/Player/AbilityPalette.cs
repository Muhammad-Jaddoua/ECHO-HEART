using Echoheart.Core;
using UnityEngine;

namespace Echoheart.Player
{
    /// <summary>Colours that identify each copyable power in effects: sword gold and steel, bow ice blues, fire orange to red.</summary>
    public static class AbilityPalette
    {
        public readonly struct Colors
        {
            public readonly Color Outer, Inner, SparkA, SparkB;

            public Colors(Color outer, Color inner, Color sparkA, Color sparkB)
            {
                Outer = outer;
                Inner = inner;
                SparkA = sparkA;
                SparkB = sparkB;
            }
        }

        private static readonly Colors Neutral = new Colors(
            new Color(0.86f, 0.93f, 0.97f), Color.white, Color.white, Color.white);
        private static readonly Colors Sword = new Colors(
            new Color(0.56f, 0.45f, 0.30f), new Color(1f, 0.80f, 0.28f), new Color(1f, 0.86f, 0.42f), new Color(0.66f, 0.68f, 0.72f));
        private static readonly Colors Bow = new Colors(
            new Color(0.14f, 0.28f, 0.80f), new Color(0.40f, 0.95f, 1f), Color.white, new Color(0.30f, 0.80f, 1f));
        private static readonly Colors Fire = new Colors(
            new Color(0.92f, 0.16f, 0.06f), new Color(1f, 0.56f, 0.08f), new Color(1f, 0.80f, 0.22f), new Color(1f, 0.28f, 0.08f));

        public static Colors For(AbilityDefinition ability)
        {
            switch (ability != null ? ability.Type : AbilityType.None)
            {
                case AbilityType.Sword: return Sword;
                case AbilityType.Bow: return Bow;
                case AbilityType.Fire: return Fire;
                default: return Neutral;
            }
        }
    }
}
