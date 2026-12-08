using System.Collections.Generic;
using Echoheart.Combat;
using UnityEngine;

namespace Echoheart.AI
{
    /// <summary>
    /// When the boss dies it first falls (death clip), then its posed body is handed to a DisintegrationEffect.
    /// The effect is not a child of the boss, so BossBrain can switch the boss off without cutting it short.
    /// </summary>
    public class BossDisintegration : MonoBehaviour
    {
        [SerializeField] private Health _health;
        [SerializeField] private Material _dissolveMaterial;
        [SerializeField] private Material _moteMaterial;
        [Tooltip("Death clip time before the body breaks up. Must be shorter than the boss's deactivate delay.")]
        [SerializeField, Min(0f)] private float _fallSeconds = 1.35f;
        [SerializeField, Min(0.1f)] private float _breakSeconds = 2.2f;

        [Header("Palette (one set per boss)")]
        [SerializeField, ColorUsage(false, true)] private Color _edgeGlow = new Color(1.8f, 0.85f, 0.25f);
        [SerializeField] private Color _moteA = new Color(0.62f, 0.58f, 0.52f);
        [SerializeField] private Color _moteB = new Color(0.95f, 0.52f, 0.12f);

        private readonly List<Renderer> _hidden = new List<Renderer>();
        private float _countdown;
        private bool _falling;
        private DisintegrationEffect _effect;

        private void OnEnable()
        {
            Restore(); // a retry switches a defeated boss back on
            _health.Died += HandleDied;
            _health.Changed += HandleChanged;
        }

        private void OnDisable()
        {
            _health.Died -= HandleDied;
            _health.Changed -= HandleChanged;
        }

        private void HandleDied()
        {
            _falling = true;
            _countdown = _fallSeconds;
        }

        private void HandleChanged(int current, int max)
        {
            if (current == max) Restore();
        }

        // LateUpdate so the snapshot takes the pose the animator produced this frame.
        private void LateUpdate()
        {
            if (!_falling) return;
            _countdown -= Time.deltaTime;
            if (_countdown > 0f) return;
            _falling = false;
            BreakUp();
        }

        private void BreakUp()
        {
            var pieces = new List<DisintegrationEffect.Piece>();
            foreach (Renderer body in GetComponentsInChildren<Renderer>())
            {
                if (!body.enabled) continue;
                Mesh mesh = null;
                if (body is SkinnedMeshRenderer skin)
                {
                    mesh = new Mesh();
                    skin.BakeMesh(mesh, true);
                }
                else if (body is MeshRenderer)
                {
                    if (body.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null && filter.sharedMesh.isReadable)
                        mesh = Instantiate(filter.sharedMesh);
                }
                else continue; // particles and trails finish by themselves

                if (mesh != null)
                    pieces.Add(new DisintegrationEffect.Piece(mesh, body.localToWorldMatrix, body.sharedMaterials));
                body.enabled = false;
                _hidden.Add(body);
            }

            if (pieces.Count == 0) return;
            _effect = new GameObject(name + " disintegration").AddComponent<DisintegrationEffect>();
            _effect.Play(pieces, _dissolveMaterial, _moteMaterial, _edgeGlow, _moteA, _moteB, _breakSeconds);
        }

        private void Restore()
        {
            _falling = false;
            if (_effect != null) Destroy(_effect.gameObject);
            foreach (Renderer body in _hidden)
                if (body != null) body.enabled = true;
            _hidden.Clear();
        }
    }
}
