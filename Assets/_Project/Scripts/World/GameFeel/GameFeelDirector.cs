using System;
using Echoheart.AI;
using Echoheart.Combat;
using Echoheart.Core;
using Echoheart.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// Drop the GameFeel prefab into any scene. It finds the player, camera and boss by itself and adds camera shake,
    /// the low-health edge and the landing squash. Every strength can be set to zero to switch that part off.
    /// </summary>
    public sealed class GameFeelDirector : MonoBehaviour
    {
        [Serializable]
        private struct Shake
        {
            [Min(0f)] public float Strength;
            [Min(0f)] public float Seconds;
            [Min(0f)] public float Frequency;
        }

        [Header("Camera shake (strength in metres)")]
        [SerializeField] private Shake _slam = new Shake { Strength = 0.4f, Seconds = 0.45f, Frequency = 26f };
        [SerializeField] private Shake _playerHit = new Shake { Strength = 0.16f, Seconds = 0.25f, Frequency = 32f };
        [SerializeField] private Shake _bossDefeat = new Shake { Strength = 0.2f, Seconds = 2.2f, Frequency = 14f };
        [Tooltip("The slam shake fades out toward this distance from the boss.")]
        [SerializeField, Min(1f)] private float _slamReach = 24f;

        [Header("Low health")]
        [Tooltip("The red edge shows at this many hearts or fewer. 1 = only on the last heart.")]
        [SerializeField, Min(0)] private int _lowHealth = 1;
        [SerializeField] private LowHealthEdge _edge;

        [Header("Squash and stretch")]
        [SerializeField] private SquashStretch _squash;

        private PlayerMotor _player;
        private Health _health;
        private CameraShake _shake;
        private BossBrain _boss;
        private BossBrain.State _bossState;
        private GameState _state = GameState.Title;
        private float _searchAt;

        private void OnEnable()
        {
            GameEvents.StateChanged += HandleState;
            GameEvents.BossDefeated += HandleBossDefeated;
        }

        private void OnDisable()
        {
            GameEvents.StateChanged -= HandleState;
            GameEvents.BossDefeated -= HandleBossDefeated;
            if (_health != null) _health.Damaged -= HandleDamaged;
            _health = null;
            _player = null;
            if (_edge != null) _edge.Low = false;
        }

        private void HandleState(GameState state) => _state = state;
        private void HandleBossDefeated() => Play(_bossDefeat, 1f);
        private void HandleDamaged(DamageInfo info) => Play(_playerHit, 1f);

        private void Play(Shake shake, float scale)
        {
            if (_shake != null) _shake.Play(shake.Strength * scale, shake.Seconds, shake.Frequency);
        }

        // The player, camera and boss can appear after this object, so keep looking until they do.
        private void Search()
        {
            if (Time.unscaledTime < _searchAt) return;
            _searchAt = Time.unscaledTime + 0.5f;
            if (_player == null)
            {
                _player = FindFirstObjectByType<PlayerMotor>();
                if (_player != null)
                {
                    if (_health != null) _health.Damaged -= HandleDamaged;
                    _health = _player.GetComponent<Health>();
                    if (_health != null) _health.Damaged += HandleDamaged;
                    if (_squash != null) _squash.Follow(_player);
                }
            }
            if (_shake == null)
            {
                var view = FindFirstObjectByType<CinemachineCamera>();
                if (view != null && !view.TryGetComponent(out _shake)) _shake = view.gameObject.AddComponent<CameraShake>();
            }
            if (_boss == null) _boss = FindFirstObjectByType<BossBrain>();
        }

        private void Update()
        {
            Search();
            if (_edge != null)
                _edge.Low = _state == GameState.Playing && _health != null && !_health.IsDead && _health.Current <= _lowHealth;

            if (_boss == null) return;
            BossBrain.State now = _boss.Current;
            if (now == BossBrain.State.Attack && _bossState != BossBrain.State.Attack && _boss.CurrentAttack == BossBrain.AttackKind.Slam)
            {
                float distance = _player != null ? Vector3.Distance(_player.transform.position, _boss.transform.position) : 0f;
                Play(_slam, Mathf.Lerp(1f, 0.25f, distance / _slamReach));
            }
            _bossState = now;
        }
    }
}
