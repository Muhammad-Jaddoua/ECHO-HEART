using Echoheart.Core;
using UnityEngine;

namespace Echoheart.Combat
{
    /// <summary>
    /// The Fire power: a held flamethrower. The ability holder calls TryUse every frame while the button is down;
    /// each call that is off cooldown burns everything in a cone once. AbilityDefinition supplies the numbers:
    /// Damage per tick, Cooldown = seconds between ticks, Range = flame reach.
    /// </summary>
    public class FlameAttack : MonoBehaviour, IAbilityAttack
    {
        private const int BufferSize = 16;

        [Tooltip("Half-angle of the flame cone, in degrees.")]
        [SerializeField, Range(5f, 90f)] private float _coneHalfAngle = 30f;
        [Tooltip("Targets this close are burned even if they are outside the cone.")]
        [SerializeField, Min(0f)] private float _pointBlankDistance = 1.2f;

        private readonly Collider[] _buffer = new Collider[BufferSize];
        private float _readyAt;

        public bool Handles(AbilityType type) => type == AbilityType.Fire;

        public bool TryUse(AbilityDefinition ability, Transform origin, Vector3 aimDirection, GameObject owner)
        {
            if (ability == null || origin == null || !Handles(ability.Type)) return false;
            if (Time.time < _readyAt) return false;
            _readyAt = Time.time + ability.Cooldown;

            Vector3 aim = aimDirection.sqrMagnitude > 0.0001f ? aimDirection.normalized : origin.forward;
            IDamageable self = owner != null ? owner.GetComponentInParent<IDamageable>() : null;
            Team team = self != null ? self.Team : Team.Player;
            LayerMask mask = team == Team.Player ? Layers.EnemiesMask : Layers.PlayerMask;
            int attackId = AttackIds.Next(); // one id per tick: a target with several colliders burns once

            int count = Physics.OverlapSphereNonAlloc(origin.position, ability.Range, _buffer, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _buffer[i];
                _buffer[i] = null;

                IDamageable target = hit.GetComponentInParent<IDamageable>();
                if (target == null) continue;

                Vector3 centre = hit.bounds.center;
                Vector3 toTarget = centre - origin.position;
                Vector3 nearest = hit.bounds.ClosestPoint(origin.position);
                bool pointBlank = (nearest - origin.position).magnitude <= _pointBlankDistance;
                if (!pointBlank && Vector3.Angle(aim, toTarget) > _coneHalfAngle) continue;
                // Walls stop the flame.
                if (Physics.Linecast(origin.position, centre, 1 << Layers.Environment, QueryTriggerInteraction.Ignore)) continue;

                target.TryApplyDamage(new DamageInfo(ability.Damage, nearest, toTarget.normalized, team, attackId, owner));
            }
            return true;
        }
    }
}
