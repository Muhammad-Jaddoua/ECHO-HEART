using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// The Island Heart's beat, shared by the HUD and the lake gate so they stay in step. The chambers bump one at a
    /// time in the order blood travels: right atrium, right ventricle, (lungs), left atrium, left ventricle, which is
    /// Stone, Frost, Cinder, Aether, then a short rest.
    /// </summary>
    public static class Merged4Beat
    {
        private const float CycleSeconds = 1.55f, StepSeconds = 0.27f, BumpSeconds = 0.25f;

        // Indexed by echo (Stone, Cinder, Frost, Aether): which bump of the cycle it takes.
        private static readonly int[] Slot = { 0, 2, 1, 3 };

        /// <summary>0 at rest, rising to 1 at the top of this chamber's bump.</summary>
        public static float Pulse(int echo, float time)
        {
            float into = Mathf.Repeat(time, CycleSeconds) - Slot[echo] * StepSeconds;
            return into >= 0f && into < BumpSeconds ? Mathf.Sin(into / BumpSeconds * Mathf.PI) : 0f;
        }
    }
}
