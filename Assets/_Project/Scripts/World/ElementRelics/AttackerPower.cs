using Echoheart.Core;
using Echoheart.Player;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// Which copied power an attack came from. DamageInfo carries only the attacker, so this reads the attacker's
    /// held ability at hit time (a shot fired just before a power swap counts as the new power; rare and harmless).
    /// </summary>
    public static class AttackerPower
    {
        public static AbilityType Of(GameObject source)
        {
            PlayerAbilityHolder holder = source != null ? source.GetComponentInParent<PlayerAbilityHolder>() : null;
            return holder != null && holder.Current != null ? holder.Current.Type : AbilityType.None;
        }
    }
}
