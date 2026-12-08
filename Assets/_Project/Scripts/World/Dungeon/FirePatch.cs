using Echoheart.Core;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// A patch of burning ground left by the Fire boss. It glows as a warning first (so it can always be dodged),
    /// then burns: every tick it hurts the player once if they stand inside, then it removes itself.
    ///
    ///   Warning --(warn time over)--> Burning --(burn time over)--> destroyed
    /// </summary>
    public sealed class FirePatch : MonoBehaviour
    {
        private enum State { Warning, Burning }

        private const int BufferSize = 8;

        [Tooltip("Shown during the warning (the glowing circle on the ground).")]
        [SerializeField] private GameObject _warningVisual;
        [Tooltip("Shown while burning (flames, glow).")]
        [SerializeField] private GameObject _burningVisual;
        [SerializeField, Min(0.1f)] private float _radius = 1.6f;
        [Tooltip("Flame shapes that flicker while burning (stretched glowing spheres).")]
        [SerializeField] private Transform[] _tongues = System.Array.Empty<Transform>();
        [Tooltip("Seconds between damage ticks while the player stands in the fire.")]
        [SerializeField, Min(0.1f)] private float _tickSeconds = 0.75f;

        private readonly Collider[] _buffer = new Collider[BufferSize];

        private State _state;
        private float _timer;
        private float _warnSeconds;
        private float _burnSeconds;
        private float _nextTick;
        private int _damage;
        private GameObject _owner;

        public float Radius => _radius;

        /// <summary>Starts the patch. Called once by whoever spawns it.</summary>
        public void Begin(float warnSeconds, float burnSeconds, int damage, GameObject owner)
        {
            _warnSeconds = Mathf.Max(0f, warnSeconds);
            _burnSeconds = Mathf.Max(0.1f, burnSeconds);
            _damage = damage;
            _owner = owner;
            _timer = 0f;
            _state = State.Warning;
            ShowFor(_state);
            if (_warnSeconds <= 0f) Ignite();
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_state == State.Warning)
            {
                // The warning circle grows to full size, so the player can read how long is left.
                if (_warningVisual != null)
                {
                    float t = _warnSeconds > 0f ? Mathf.Clamp01(_timer / _warnSeconds) : 1f;
                    Vector3 s = _warningVisual.transform.localScale;
                    float d = Mathf.Lerp(0.4f, 1f, t) * _radius * 2f;
                    _warningVisual.transform.localScale = new Vector3(d, s.y, d);
                }
                if (_timer >= _warnSeconds) Ignite();
                return;
            }

            Flicker();
            if (_timer >= _nextTick)
            {
                _nextTick = _timer + _tickSeconds;
                Burn();
            }
            if (_timer >= _burnSeconds) Destroy(gameObject);
        }

        private void Ignite()
        {
            _state = State.Burning;
            _timer = 0f;
            _nextTick = 0f; // the first burn lands the moment it ignites
            ShowFor(_state);
        }

        private void Burn()
        {
            int attackId = AttackIds.Next(); // one id per tick: the player's several colliders are hurt once
            Vector3 centre = transform.position + Vector3.up * 0.5f;
            int count = Physics.OverlapSphereNonAlloc(centre, _radius, _buffer, Layers.PlayerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _buffer[i];
                _buffer[i] = null;
                IDamageable victim = hit.GetComponentInParent<IDamageable>();
                if (victim == null) continue;
                Vector3 dir = hit.bounds.center - transform.position;
                dir.y = 0f;
                dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
                victim.TryApplyDamage(new DamageInfo(_damage, hit.bounds.center, dir, Team.Enemy, attackId, _owner));
            }
        }

        // Each tongue keeps its authored size as the base and stretches up and down at its own rate.
        private Vector3[] _tongueBase;

        private void Flicker()
        {
            if (_tongues.Length == 0) return;
            if (_tongueBase == null)
            {
                _tongueBase = new Vector3[_tongues.Length];
                for (int i = 0; i < _tongues.Length; i++) _tongueBase[i] = _tongues[i] != null ? _tongues[i].localScale : Vector3.one;
            }
            // Flames rise in quickly and die down at the end.
            float life = Mathf.Min(1f, _timer / 0.25f) * Mathf.Clamp01((_burnSeconds - _timer) / 0.5f);
            for (int i = 0; i < _tongues.Length; i++)
            {
                if (_tongues[i] == null) continue;
                float wave = 0.8f + 0.3f * Mathf.Sin(Time.time * (9f + i * 2.3f) + i * 1.7f);
                Vector3 b = _tongueBase[i];
                _tongues[i].localScale = new Vector3(b.x * life, b.y * wave * life, b.z * life);
            }
        }

        private void ShowFor(State state)
        {
            if (_warningVisual != null) _warningVisual.SetActive(state == State.Warning);
            if (_burningVisual != null) _burningVisual.SetActive(state == State.Burning);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0f);
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
    }
}
