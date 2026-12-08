using Echoheart.AI;
using Echoheart.Core;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>Starts the dungeon boss when the player steps into its room. BeginEncounter is safe to repeat.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class DungeonBossRoom : MonoBehaviour
    {
        [SerializeField] private BossBrain _boss;

        private void Awake() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject.layer != Layers.Player || _boss == null || !_boss.isActiveAndEnabled) return;
            _boss.BeginEncounter();
        }
    }
}
