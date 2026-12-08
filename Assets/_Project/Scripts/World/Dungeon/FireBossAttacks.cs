using System.Collections.Generic;
using Echoheart.AI;
using Echoheart.Combat;
using Echoheart.Core;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// Adds fire to the shared boss AI without changing it. BossBrain still decides when and which attack happens;
    /// this watches for its Attack state and adds to each attack:
    ///   Ranged -> two extra fireballs in a fan, and an eruption under the player (warning circle, then fire)
    ///   Slam   -> a ring of fire bursts out around the boss
    /// Every fire patch warns before it burns, so each one can be dodged. Patches are cleared when the boss is
    /// beaten, when the player dies, and on any retry.
    /// </summary>
    [RequireComponent(typeof(BossBrain))]
    public sealed class FireBossAttacks : MonoBehaviour, IResettable
    {
        [SerializeField] private FirePatch _patchPrefab;
        [Tooltip("Where the extra fireballs spawn. Use the same muzzle as BossBrain.")]
        [SerializeField] private Transform _muzzle;

        [Header("Fireball fan (ranged)")]
        [SerializeField, Min(0)] private int _extraFireballsPerSide = 1;
        [SerializeField, Range(0f, 45f)] private float _fanAngle = 20f;

        [Header("Eruption under the player (ranged)")]
        [SerializeField] private bool _eruption = true;
        [SerializeField, Min(0f)] private float _eruptionWarnSeconds = 1.1f;
        [SerializeField, Min(0.1f)] private float _eruptionBurnSeconds = 2.5f;

        [Header("Ring of fire (slam)")]
        [SerializeField, Min(0)] private int _ringCount = 8;
        [Tooltip("Just outside the slam, so a player who stayed close for the Sword is not punished.")]
        [SerializeField, Min(0f)] private float _ringRadius = 6.5f;
        [SerializeField, Min(0f)] private float _ringWarnSeconds = 0.5f;
        [SerializeField, Min(0.1f)] private float _ringBurnSeconds = 3f;

        [SerializeField, Min(0)] private int _fireDamage = 1;

        private const int ScanSize = 4;

        private readonly List<FirePatch> _patches = new List<FirePatch>();
        private readonly Collider[] _scan = new Collider[ScanSize];
        private BossBrain _brain;
        private BossBrain.State _lastState;

        private void Awake()
        {
            _brain = GetComponent<BossBrain>();
            _lastState = _brain.Current;
        }

        private void OnEnable()
        {
            GameEvents.PlayerDied -= ClearPatches;
            GameEvents.PlayerDied += ClearPatches;
        }

        private void OnDisable()
        {
            GameEvents.PlayerDied -= ClearPatches;
            ClearPatches(); // a beaten boss is switched off: its fire goes with it
        }

        private void Update()
        {
            BossBrain.State state = _brain.Current;
            if (state == _lastState) return;
            _lastState = state;

            // Entering Attack happens once per attack, so each extra effect fires exactly once.
            if (state == BossBrain.State.Attack)
            {
                if (_brain.CurrentAttack == BossBrain.AttackKind.Ranged) RangedExtras();
                else if (_brain.CurrentAttack == BossBrain.AttackKind.Slam) RingOfFire();
            }
            else if (state == BossBrain.State.Defeated)
            {
                ClearPatches();
            }
        }

        private void RangedExtras()
        {
            BossDefinition def = _brain.Definition;
            Transform player = FindPlayer(def.SightRange);

            if (def.ProjectilePrefab != null && _extraFireballsPerSide > 0)
            {
                Vector3 origin = _muzzle != null ? _muzzle.position : transform.position + Vector3.up * 1.5f;
                Vector3 aim = player != null ? (player.position + Vector3.up - origin).normalized : transform.forward;
                for (int i = 1; i <= _extraFireballsPerSide; i++)
                {
                    Fireball(origin, Quaternion.AngleAxis(_fanAngle * i, Vector3.up) * aim, def);
                    Fireball(origin, Quaternion.AngleAxis(-_fanAngle * i, Vector3.up) * aim, def);
                }
            }

            if (_eruption && player != null) Spawn(GroundBelow(player.position), _eruptionWarnSeconds, _eruptionBurnSeconds);
        }

        private void Fireball(Vector3 origin, Vector3 direction, BossDefinition def)
        {
            GameObject shot = Instantiate(def.ProjectilePrefab, origin, Quaternion.LookRotation(direction));
            if (!shot.TryGetComponent(out Projectile projectile))
            {
                Destroy(shot);
                return;
            }
            projectile.Launch(direction, def.ProjectileSpeed, def.ProjectileRange, def.RangedDamage, Team.Enemy, gameObject, Layers.PlayerMask);
        }

        private void RingOfFire()
        {
            for (int i = 0; i < _ringCount; i++)
            {
                float angle = i * Mathf.PI * 2f / _ringCount;
                Vector3 pos = transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * _ringRadius;
                Spawn(GroundBelow(pos), _ringWarnSeconds, _ringBurnSeconds);
            }
        }

        private void Spawn(Vector3 position, float warn, float burn)
        {
            if (_patchPrefab == null) return;
            FirePatch patch = Instantiate(_patchPrefab, position, Quaternion.identity);
            patch.Begin(warn, burn, _fireDamage, gameObject);
            _patches.Add(patch);
            _patches.RemoveAll(p => p == null); // patches destroy themselves when they burn out
        }

        private Transform FindPlayer(float range)
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, range, _scan, Layers.PlayerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Health h = _scan[i].GetComponentInParent<Health>();
                if (h != null && !h.IsDead) return h.transform;
            }
            return null;
        }

        // Fire sits on the floor even if the player is mid-jump.
        private Vector3 GroundBelow(Vector3 point)
        {
            Vector3 from = point + Vector3.up * 2f;
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 12f, 1 << Layers.Environment, QueryTriggerInteraction.Ignore))
                return hit.point + Vector3.up * 0.03f;
            return new Vector3(point.x, transform.position.y + 0.03f, point.z);
        }

        private void ClearPatches()
        {
            foreach (FirePatch p in _patches) if (p != null) Destroy(p.gameObject);
            _patches.Clear();
        }

        public void ResetFor(RetryScope scope) => ClearPatches();
    }
}
