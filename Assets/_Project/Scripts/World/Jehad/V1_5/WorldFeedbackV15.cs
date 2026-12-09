using System.Collections.Generic;
using Echoheart.AI;
using Echoheart.Audio;
using Echoheart.Combat;
using Echoheart.Core;
using Echoheart.Player;
using Echoheart.UI;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>Scene-owned presentation coordinator; uses existing contracts without awarding items or damage.</summary>
    public sealed class WorldFeedbackV15 : MonoBehaviour
    {
        [SerializeField] private SessionFlowV13 _flow;
        [SerializeField] private WorldAudioV15 _audio;
        [SerializeField] private WorldParticlesV15 _particles;
        [SerializeField] private WorldToastV15 _toast;
        [SerializeField] private RelicCounterV13 _relics;
        [SerializeField] private EnemyPopulationV14 _population;
        [SerializeField] private ArenaEncounterV13 _arena;
        [SerializeField] private Material _warningMaterial;
        [SerializeField] private Transform _heart;
        private readonly HashSet<Health> _bound = new HashSet<Health>();
        private bool[] _collected;
        private CharacterController _controller;
        private Echoheart.Player.PlayerMotor _motor;
        private bool _rolling;
        private PlayerAbilityHolder _holder;
        private PlayerInhale _inhale;
        private Vector3 _lastPlayer;
        private float _walked, _nextStep, _movementAfter;
        private bool _grounded, _refresh;
        private BossBrain _presentedBoss;
        public bool Playing => _flow != null && _flow.State == GameState.Playing;
        public WorldAudioV15 Audio => _audio;
        public WorldParticlesV15 Particles => _particles;
        public bool ExternalAirborneCues { get; set; }
        public bool LocalPlayerHitFeedback { get; set; }

        private void OnEnable()
        {
            GameEvents.RetryRequested += HandleRetry;
            GameEvents.AbilityChanged += HandlePower;
            GameEvents.BossDefeated += HandleBossDefeated;
            GameEvents.GameCompleted += HandleComplete;
        }
        private void OnDisable()
        {
            GameEvents.RetryRequested -= HandleRetry;
            GameEvents.AbilityChanged -= HandlePower;
            GameEvents.BossDefeated -= HandleBossDefeated;
            GameEvents.GameCompleted -= HandleComplete;
        }
        private void Start()
        {
            if (_flow == null || _audio == null || _particles == null || _relics == null)
            { Debug.LogError("V1.5 feedback references are missing.", this); enabled = false; return; }
            _collected = new bool[_relics.Total];
            if (_flow.Player.Player != null)
            {
                _controller = _flow.Player.Player.GetComponent<CharacterController>();
                _holder = _flow.Player.Player.GetComponent<PlayerAbilityHolder>();
                _inhale = _flow.Player.Player.GetComponent<PlayerInhale>();
            }
            Bind(_flow.Player.Health, null); _refresh = true;
        }
        private void Bind(Health health, EnemyBrain enemy)
        {
            if (health == null || !_bound.Add(health)) return;
            ActorFeedbackV15 presenter = health.gameObject.AddComponent<ActorFeedbackV15>(); presenter.Bind(this, health, enemy);
        }
        /// <summary>Gives a boss that is not the arena boss its attack, hurt and defeat sounds.
        /// Pass no warning material when the boss already draws its own warnings.</summary>
        public void PresentBoss(BossBrain boss)
        {
            if (boss == null || (_arena != null && _arena.Boss == boss) || boss.GetComponent<GuardianFeedbackV15>() != null) return;
            Bind(boss.GetComponent<Health>(), null);
            boss.gameObject.AddComponent<GuardianFeedbackV15>().Bind(boss, this, null);
            boss.Defeated += () => { if (boss != null) _audio.PlayWorld(WorldCueV15.BossDefeat, boss.transform.position); };
        }
        private void HandleRetry(RetryScope scope) { _refresh = true; _walked = 0f; _movementAfter = Time.time + 0.3f; }
        private void HandlePower(AbilityDefinition ability)
        {
            if (Playing && ability != null && !_refresh) _audio.PlayWorld(WorldCueV15.Power, _flow.Player.Player.position + Vector3.up);
        }
        private void HandleBossDefeated()
        {
            if (_arena != null && _arena.Boss != null)
            { _audio.PlayWorld(WorldCueV15.BossDefeat, _arena.Boss.transform.position); _particles.Burst(WorldBurstV15.Capture, _arena.Boss.transform.position + Vector3.up); }
        }
        private void HandleComplete() { if (_heart != null) _particles.Burst(WorldBurstV15.Restore, _heart.position); }
        private void LateUpdate()
        {
            if (_collected == null) return;
            foreach (EnemySpawner source in _population.Spawners)
                if (source != null && source.Current != null) Bind(source.Current.GetComponent<Health>(), source.Current);
            if (_arena != null && _arena.Boss != null && _presentedBoss != _arena.Boss)
            {
                _presentedBoss = _arena.Boss; Bind(_presentedBoss.GetComponent<Health>(), null);
                var presenter = _presentedBoss.gameObject.AddComponent<GuardianFeedbackV15>(); presenter.Bind(_presentedBoss, this, _warningMaterial);
            }
            _audio.Hold(WorldCueV15.Fire, Playing && _holder != null && _holder.IsFlaming);
            _audio.Hold(WorldCueV15.Inhale, Playing && _inhale != null && _inhale.IsSucking);
            for (int i = 0; i < _collected.Length; i++)
            {
                HiddenRelicV12 relic = _relics.Relics[i]; if (relic == null) continue;
                if (!_refresh && Playing && relic.Collected && !_collected[i])
                {
                    _audio.PlayWorld(WorldCueV15.Relic, relic.transform.position);
                    _particles.Burst(WorldBurstV15.Relic, relic.transform.position);
                    if (_toast != null) _toast.Show("Relic found  ·  " + Friendly(relic.DisplayName));
                }
                if (_flow.State != GameState.Paused || _refresh) _collected[i] = relic.Collected;
            }
            if (_flow.Player.Player != null)
            {
                Vector3 position = _flow.Player.Player.position;
                float distance = new Vector2(position.x - _lastPlayer.x, position.z - _lastPlayer.z).magnitude;
                bool grounded = _controller != null && _controller.isGrounded;
                if (_motor == null && _controller != null) _motor = _controller.GetComponent<Echoheart.Player.PlayerMotor>();
                bool rolling = _motor != null && _motor.IsRolling;
                if (Playing && rolling && !_rolling)
                {
                    _audio.PlayWorld(WorldCueV15.Roll, position);
                    _particles.Burst(WorldBurstV15.Dust, position - Vector3.up * 0.2f);
                }
                _rolling = rolling;
                if (Playing && !_refresh && Time.time >= _movementAfter && distance < 8f)
                {
                    if (!ExternalAirborneCues && (_motor == null || !_motor.IsSwimming))
                    {
                        if (!grounded && _grounded) _audio.PlayWorld(WorldCueV15.Jump, position);
                        if (grounded && !_grounded) { _audio.PlayWorld(WorldCueV15.Land, position); _particles.Burst(WorldBurstV15.Dust, position - Vector3.up * 0.7f); }
                    }
                    if (grounded)
                    {
                        _walked += distance;
                        if (_walked >= 2.2f && Time.time >= _nextStep)
                        {
                            WorldCueV15 cue = _audio.Region == MusicRegionV15.Lake && position.y < 3.2f ? WorldCueV15.StepWater :
                                _audio.Region == MusicRegionV15.Alpine ? WorldCueV15.StepStone : WorldCueV15.StepGrass;
                            _audio.PlayWorld(cue, position); _particles.Burst(WorldBurstV15.Dust, position - Vector3.up * 0.7f);
                            _walked = 0f; _nextStep = Time.time + 0.3f;
                        }
                    }
                }
                _lastPlayer = position; _grounded = grounded;
            }
            _refresh = false;
        }
        public void Discover(string name, Vector3 position, WorldCueV15 sound, WorldBurstV15 burst)
        {
            if (!Playing) return;
            _audio.PlayWorld(sound, position); _particles.Burst(burst, position);
            if (_toast != null) _toast.Show("Secret discovered  ·  " + name);
        }
        private static string Friendly(string value)
        {
            if (string.IsNullOrEmpty(value)) return "Hidden relic";
            var result = new System.Text.StringBuilder();
            for (int i = 0; i < value.Length; i++) { if (i > 0 && char.IsUpper(value[i])) result.Append(' '); result.Append(value[i]); }
            return result.ToString();
        }
        // Bind to actual successful SwordAttack._onSwing / ProjectileAttack._onFired hooks once the player exists.
        public void SwordUsed() => AbilityUsed(AbilityType.Sword);
        public void RangedUsed() { if (_flow.Player.CurrentAbility != null) AbilityUsed(_flow.Player.CurrentAbility.Type); }
        private void AbilityUsed(AbilityType type)
        {
            if (!Playing || _flow.Player.Player == null) return;
            Vector3 position = _flow.Player.Player.position + Vector3.up;
            _audio.PlayWorld(type == AbilityType.Sword ? WorldCueV15.Sword : type == AbilityType.Bow ? WorldCueV15.Bow : WorldCueV15.Fire, position);
            _particles.Burst(type == AbilityType.Fire ? WorldBurstV15.Hit : WorldBurstV15.Capture, position + _flow.Player.Player.forward);
        }
    }
}
