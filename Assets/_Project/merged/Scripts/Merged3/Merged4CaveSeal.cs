using Echoheart.AI;
using Echoheart.Core;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// A wall of icicles that rises across the cave mouth when its guardian's fight starts, so the player cannot walk
    /// out, and melts away when the guardian falls or the fight is retried. The trigger that starts the fight sits
    /// inside the cave, so the player is never on the wrong side of it.
    /// </summary>
    public sealed class Merged4CaveSeal : MonoBehaviour, IResettable
    {
        [SerializeField] private BossBrain _boss;
        [SerializeField] private Mesh _spike;
        [SerializeField] private Material _ice;
        [Tooltip("Across the passage (local z), in metres.")]
        [SerializeField, Min(2f)] private float _width = 15f;
        [SerializeField, Min(2f)] private float _height = 7f;
        [SerializeField, Min(0.1f)] private float _riseSeconds = 1.1f;

        private const float Spacing = 1.45f;
        private Transform[] _spikes;
        private float[] _heights;
        private BoxCollider _block;
        private float _amount, _target;

        private void Awake()
        {
            int count = Mathf.CeilToInt(_width / Spacing) + 1;
            _spikes = new Transform[count];
            _heights = new float[count];
            var random = new System.Random(11);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Seal icicle " + i) { layer = Layers.Environment };
                go.transform.SetParent(transform, false);
                float z = (i - (count - 1) * 0.5f) * Spacing;
                go.transform.localPosition = new Vector3((float)(random.NextDouble() - 0.5) * 0.7f, -0.2f, z);
                go.transform.localRotation = Quaternion.Euler((float)(random.NextDouble() - 0.5) * 10f, (float)random.NextDouble() * 360f, (float)(random.NextDouble() - 0.5) * 10f);
                go.AddComponent<MeshFilter>().sharedMesh = _spike;
                go.AddComponent<MeshRenderer>().sharedMaterial = _ice;
                _spikes[i] = go.transform;
                _heights[i] = _height * (0.8f + (float)random.NextDouble() * 0.4f);
                go.transform.localScale = Vector3.zero;
            }
            _block = new GameObject("Seal block") { layer = Layers.Environment }.AddComponent<BoxCollider>();
            _block.transform.SetParent(transform, false);
            _block.size = new Vector3(1.6f, _height * 1.5f, _width + 1f);
            _block.center = new Vector3(0f, _height * 0.5f, 0f);
            _block.enabled = false;
        }

        private void OnEnable()
        {
            if (_boss == null) return;
            _boss.EncounterStarted += Close;
            _boss.Defeated += Open;
        }

        private void OnDisable()
        {
            if (_boss == null) return;
            _boss.EncounterStarted -= Close;
            _boss.Defeated -= Open;
        }

        private void Close() { _target = 1f; _block.enabled = true; }

        private void Open() { _target = 0f; _block.enabled = false; }

        // A retry puts the player back outside the cave, so the way must be open at once.
        public void ResetFor(RetryScope scope) { Open(); _amount = 0f; Apply(); }

        private void Update()
        {
            if (Mathf.Approximately(_amount, _target)) return;
            _amount = Mathf.MoveTowards(_amount, _target, Time.deltaTime / _riseSeconds * (_target > _amount ? 1f : 2f));
            Apply();
        }

        private void Apply()
        {
            float k = Mathf.SmoothStep(0f, 1f, _amount);
            for (int i = 0; i < _spikes.Length; i++)
                _spikes[i].localScale = new Vector3(1.9f, _heights[i], 1.9f) * k;
        }
    }
}
