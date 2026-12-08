using System.Collections.Generic;
using Echoheart.AI;
using Echoheart.Audio;
using Echoheart.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoheart.World
{
    /// <summary>
    /// Bushes shake, rustle and drop a few leaves when the player, an enemy or a boss brushes them. Grass and flowers
    /// bend underfoot. The shake itself is drawn by the Echoheart/Foliage shader; this only says where and when.
    /// </summary>
    public sealed class FoliageRustle : MonoBehaviour
    {
        private const int ShakeSlots = 24;   // must match the shader
        private const int BenderSlots = 8;   // must match the shader
        private const float CellSize = 4f;

        private static readonly int Shakes = Shader.PropertyToID("_EchoShakes");
        private static readonly int ShakeStrengths = Shader.PropertyToID("_EchoShakeStrengths");
        private static readonly int Benders = Shader.PropertyToID("_EchoBenders");

        [Header("Which plants make noise (the rest only bend)")]
        [SerializeField] private string[] _bushNames = { "bush", "shrub" };

        [Header("Sound")]
        [SerializeField] private AudioClip[] _rustles;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.6f;
        [SerializeField, Min(0f)] private float _minimumGap = 0.1f;
        [SerializeField, Min(1f)] private float _hearingRange = 28f;

        [Header("Leaves")]
        [SerializeField] private Material _leafMaterial;
        [SerializeField, Min(0)] private int _leavesPerShake = 5;
        [SerializeField] private Color _leafA = new Color(0.45f, 0.72f, 0.25f);
        [SerializeField] private Color _leafB = new Color(0.78f, 0.80f, 0.28f);

        private struct Bush
        {
            public Vector3 Position;
            public float Radius;
        }

        private sealed class Walker
        {
            public Transform Body;
            public float Radius, Strength;
            public Vector3 Last;
            public readonly HashSet<int> Touching = new HashSet<int>();
        }

        private readonly List<Bush> _bushes = new List<Bush>();
        private readonly Dictionary<Vector2Int, List<int>> _grid = new Dictionary<Vector2Int, List<int>>();
        private readonly Dictionary<Transform, Walker> _walkers = new Dictionary<Transform, Walker>();
        private readonly Dictionary<int, float> _readyAt = new Dictionary<int, float>();
        private readonly HashSet<int> _now = new HashSet<int>();
        private readonly Vector4[] _shakes = new Vector4[ShakeSlots];
        private readonly float[] _strengths = new float[ShakeSlots];
        private readonly Vector4[] _benders = new Vector4[BenderSlots];
        private readonly AudioSource[] _voices = new AudioSource[5];
        private ParticleSystem _leaves;
        private WorldAudioV15 _audio;
        private float _scanAt, _soundAt;
        private int _slot, _voice;

        public int BushCount => _bushes.Count;
        public int ShakeCount { get; private set; }

        private void Start()
        {
            CollectBushes();
            for (int i = 0; i < _voices.Length; i++) _voices[i] = Voice(i);
            if (_leafMaterial != null) _leaves = Leaves();
            for (int i = 0; i < ShakeSlots; i++) _shakes[i] = new Vector4(0f, -1000f, 0f, -100f);
            for (int i = 0; i < BenderSlots; i++) _benders[i] = new Vector4(0f, -1000f, 0f, 0.1f);
            Publish();
        }

        private bool IsBush(string meshName)
        {
            string lower = meshName.ToLowerInvariant();
            foreach (string part in _bushNames)
                if (lower.Contains(part)) return true;
            return false;
        }

        private void CollectBushes()
        {
            var instances = new List<(Mesh mesh, Matrix4x4 matrix)>();
            foreach (InstancedFoliageV12 foliage in FindObjectsByType<InstancedFoliageV12>(FindObjectsSortMode.None))
                foliage.Collect(instances);
            foreach (MeshRenderer renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                    instances.Add((filter.sharedMesh, renderer.localToWorldMatrix));

            foreach ((Mesh mesh, Matrix4x4 matrix) in instances)
            {
                if (mesh == null || !IsBush(mesh.name)) continue;
                Vector3 position = matrix.GetColumn(3);
                Vector3 size = matrix.lossyScale;
                float radius = Mathf.Max(mesh.bounds.extents.x * size.x, mesh.bounds.extents.z * size.z);
                Vector2Int cell = Cell(position);
                if (!_grid.TryGetValue(cell, out List<int> list)) _grid[cell] = list = new List<int>();
                list.Add(_bushes.Count);
                _bushes.Add(new Bush { Position = position, Radius = Mathf.Clamp(radius, 0.3f, 2.5f) });
            }
        }

        private static Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));

        private void ScanWalkers()
        {
            foreach (PlayerMotor player in FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None)) Track(player.transform, 0.45f, 1f);
            foreach (EnemyBrain enemy in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) Track(enemy.transform, 0.55f, 0.9f);
            foreach (BossBrain boss in FindObjectsByType<BossBrain>(FindObjectsSortMode.None)) Track(boss.transform, 1.6f, 1.8f);
        }

        private void Track(Transform body, float radius, float strength)
        {
            if (!_walkers.ContainsKey(body))
                _walkers[body] = new Walker { Body = body, Radius = radius, Strength = strength, Last = body.position };
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            if (Time.time >= _scanAt)
            {
                _scanAt = Time.time + 0.5f;
                ScanWalkers();
            }
            if (_audio == null) _audio = FindFirstObjectByType<WorldAudioV15>();
            Camera view = Camera.main;
            int bender = 0;
            foreach (Walker walker in _walkers.Values)
            {
                if (walker.Body == null || !walker.Body.gameObject.activeInHierarchy) continue;
                Vector3 position = walker.Body.position;
                float speed = Vector3.Distance(position, walker.Last) / Time.deltaTime;
                if (speed > 40f) speed = 0f; // teleports are not footsteps
                walker.Last = position;

                bool near = view != null && (view.transform.position - position).sqrMagnitude < 40f * 40f;
                if (bender < BenderSlots && near) _benders[bender++] = new Vector4(position.x, position.y, position.z, walker.Radius + 0.5f);
                Brush(walker, position, speed, view);
            }
            for (; bender < BenderSlots; bender++) _benders[bender] = new Vector4(0f, -1000f, 0f, 0.1f);
            Publish();
        }

        private void Brush(Walker walker, Vector3 position, float speed, Camera view)
        {
            _now.Clear();
            Vector2Int centre = Cell(position);
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                if (!_grid.TryGetValue(centre + new Vector2Int(x, z), out List<int> list)) continue;
                foreach (int index in list)
                {
                    Bush bush = _bushes[index];
                    Vector3 apart = position - bush.Position;
                    if (Mathf.Abs(apart.y) > 3f) continue;
                    apart.y = 0f;
                    float reach = bush.Radius * 0.75f + walker.Radius;
                    if (apart.sqrMagnitude > reach * reach) continue;

                    _now.Add(index);
                    bool entering = !walker.Touching.Contains(index);
                    _readyAt.TryGetValue(index, out float ready);
                    // A fresh touch shakes hard; pushing on through keeps it stirring now and then.
                    if (speed > 0.4f && Time.time >= ready)
                    {
                        _readyAt[index] = Time.time + 0.45f;
                        Shake(bush, position, walker.Strength * (entering ? 1f : 0.6f), view);
                    }
                }
            }
            walker.Touching.Clear();
            walker.Touching.UnionWith(_now);
        }

        private void Shake(Bush bush, Vector3 from, float strength, Camera view)
        {
            ShakeCount++;
            // The shader pushes plants away from the point, so put the point on the walker's side of the bush.
            Vector3 push = bush.Position - from;
            push.y = 0f;
            Vector3 point = bush.Position - push.normalized * 0.35f;
            _shakes[_slot] = new Vector4(point.x, bush.Position.y, point.z, Time.timeSinceLevelLoad);
            _strengths[_slot] = strength;
            _slot = (_slot + 1) % ShakeSlots;

            if (view == null || (view.transform.position - bush.Position).sqrMagnitude > _hearingRange * _hearingRange) return;
            if (_leaves != null)
            {
                for (int i = 0; i < _leavesPerShake; i++)
                {
                    var leaf = new ParticleSystem.EmitParams
                    {
                        position = bush.Position + Vector3.up * Random.Range(0.4f, 0.9f) + Random.insideUnitSphere * (bush.Radius * 0.6f),
                        velocity = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.6f, 1.8f), Random.Range(-0.9f, 0.9f)),
                        startColor = Color.Lerp(_leafA, _leafB, Random.value),
                        startSize = Random.Range(0.09f, 0.17f),
                        startLifetime = Random.Range(0.6f, 1.2f),
                        rotation = Random.Range(0f, 360f)
                    };
                    _leaves.Emit(leaf, 1);
                }
            }
            if (_rustles == null || _rustles.Length == 0 || Time.time < _soundAt) return;
            _soundAt = Time.time + _minimumGap;
            AudioSource source = _voices[_voice];
            _voice = (_voice + 1) % _voices.Length;
            source.transform.position = bush.Position;
            source.pitch = Random.Range(0.9f, 1.12f);
            source.volume = (_audio != null ? _audio.SfxVolume : 0.8f) * _volume * Mathf.Clamp01(strength);
            source.clip = _rustles[Random.Range(0, _rustles.Length)];
            source.Play();
        }

        private void Publish()
        {
            Shader.SetGlobalVectorArray(Shakes, _shakes);
            Shader.SetGlobalFloatArray(ShakeStrengths, _strengths);
            Shader.SetGlobalVectorArray(Benders, _benders);
        }

        private AudioSource Voice(int index)
        {
            var go = new GameObject("Rustle " + index);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 6f;
            source.maxDistance = _hearingRange;
            return source;
        }

        private ParticleSystem Leaves()
        {
            var go = new GameObject("Rustled leaves");
            go.transform.SetParent(transform, false);
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.maxParticles = 150;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.35f;
            main.startSpeed = 0f;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _leafMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            system.Play();
            return system;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < ShakeSlots; i++) _strengths[i] = 0f;
            for (int i = 0; i < BenderSlots; i++) _benders[i] = new Vector4(0f, -1000f, 0f, 0.1f);
            Publish();
        }
    }
}
