using Echoheart.AI;
using Echoheart.Audio;
using Echoheart.Combat;
using Echoheart.Core;
using Echoheart.Player;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>Reads existing health/removal/state signals. Never changes health, AI, or ability ownership.</summary>
    public sealed class ActorFeedbackV15 : MonoBehaviour
    {
        private WorldFeedbackV15 _feedback;
        private Health _health;
        private EnemyBrain _enemy;
        private EnemyBrain.State _lastState;
        private Renderer[] _renderers;
        private Color[] _baseColors;
        // Created lazily: Unity forbids MaterialPropertyBlock in a field initializer when the component is AddComponent'ed.
        private MaterialPropertyBlock _blockInstance;
        private MaterialPropertyBlock _block => _blockInstance ??= new MaterialPropertyBlock();
        private float _flashUntil;
        private float _shotAt;
        private bool _shoots;
        private bool _flashing;
        public void Bind(WorldFeedbackV15 feedback, Health health, EnemyBrain enemy)
        {
            Unbind(); _feedback = feedback; _health = health; _enemy = enemy;
            _shoots = GetComponent<RangedEnemyAttack>() != null;
            _renderers = GetComponentsInChildren<Renderer>(true); _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                Material material = _renderers[i].sharedMaterial;
                _baseColors[i] = material != null && material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
            }
            if (isActiveAndEnabled) Subscribe();
        }
        private void OnEnable() { _lastState = _enemy != null ? _enemy.Current : EnemyBrain.State.Idle; Subscribe(); }
        private void Subscribe()
        {
            if (_health != null) { _health.Damaged -= HandleHit; _health.Damaged += HandleHit; _health.Changed -= HandleHealth; _health.Changed += HandleHealth; }
            if (_enemy != null) { _enemy.Removed -= HandleRemoved; _enemy.Removed += HandleRemoved; }
        }
        private void Unbind()
        {
            if (_health != null) { _health.Damaged -= HandleHit; _health.Changed -= HandleHealth; }
            if (_enemy != null) _enemy.Removed -= HandleRemoved;
        }
        private void OnDisable() { Unbind(); Restore(); }
        private void HandleHealth(int current, int maximum) { if (current == maximum) Restore(); }
        private void HandleHit(DamageInfo hit)
        {
            if (_feedback == null || !_feedback.Playing || (_enemy != null && _enemy.Current == EnemyBrain.State.BeingInhaled)) return;
            Vector3 point = hit.Point.sqrMagnitude > 0.001f ? hit.Point : transform.position + Vector3.up;
            if (_feedback.LocalPlayerHitFeedback && HitFeedbackPointV123.UseActor(_health != null && _health.Team == Team.Player, (point - transform.position).sqrMagnitude))
                point = transform.position + Vector3.up;
            _feedback.Audio.PlayWorld(_health.Team == Team.Player ? WorldCueV15.PlayerHurt : WorldCueV15.Hit, point);
            _feedback.Particles.Burst(WorldBurstV15.Hit, point);
            // The player has its own stronger flash (PlayerHitFeedback); a tint here would override its colour.
            if (_health.Team == Team.Player) return;
            _flashUntil = Time.time + 0.12f; _flashing = true; Tint(new Color(1f, 0.88f, 0.65f));
        }
        private void HandleRemoved(EnemyBrain enemy)
        {
            if (_feedback == null || !_feedback.Playing) return;
            bool defeated = _health != null && _health.IsDead;
            _feedback.Audio.PlayWorld(defeated ? WorldCueV15.Defeat : WorldCueV15.Capture, transform.position + Vector3.up);
            if (defeated) { _feedback.Particles.Burst(WorldBurstV15.Hit, transform.position + Vector3.up); return; }
            // The swallow puff keeps the colours of the power that was just copied.
            AbilityPalette.Colors palette = AbilityPalette.For(enemy.GrantedAbility);
            _feedback.Particles.Burst(WorldBurstV15.Capture, transform.position + Vector3.up, new ParticleSystem.MinMaxGradient(palette.Inner, palette.SparkB));
        }
        private void Update()
        {
            if (_flashing && Time.time >= _flashUntil) Restore();
            if (_enemy == null || _feedback == null) return;
            if (_feedback.Playing && _enemy.enabled && _enemy.Current == EnemyBrain.State.Attack && _lastState != EnemyBrain.State.Attack)
            {
                // Shooters get their own warning, then a shot sound when the windup ends.
                _feedback.Audio.PlayWorld(_shoots ? WorldCueV15.RangedWarning : WorldCueV15.EnemyWarning, transform.position + Vector3.up);
                _shotAt = _shoots ? Time.time + _enemy.Definition.AttackWindup : 0f;
            }
            if (_shotAt > 0f && Time.time >= _shotAt)
            {
                _shotAt = 0f;
                if (_feedback.Playing && _enemy.Current == EnemyBrain.State.Attack)
                    _feedback.Audio.PlayWorld(WorldCueV15.RangedShot, transform.position + Vector3.up);
            }
            _lastState = _enemy.Current;
        }
        private void Tint(Color color)
        {
            if (_renderers == null) return;
            foreach (Renderer renderer in _renderers) if (renderer != null) { renderer.GetPropertyBlock(_block); _block.SetColor("_BaseColor", color); renderer.SetPropertyBlock(_block); }
        }
        private void Restore()
        {
            if (_renderers != null) for (int i = 0; i < _renderers.Length; i++) if (_renderers[i] != null)
            { _renderers[i].GetPropertyBlock(_block); _block.SetColor("_BaseColor", _baseColors[i]); _renderers[i].SetPropertyBlock(_block); }
            _flashing = false;
        }
    }
}
