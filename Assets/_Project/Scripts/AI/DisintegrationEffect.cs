using System.Collections.Generic;
using Echoheart.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoheart.AI
{
    /// <summary>
    /// A frozen copy of a body that crumbles from the top down, shedding rising motes exactly where it vanishes.
    /// When the body is gone nothing new is emitted; the last motes drift up, fade, and the object destroys itself.
    /// </summary>
    public class DisintegrationEffect : MonoBehaviour
    {
        public readonly struct Piece
        {
            public readonly Mesh Mesh;
            public readonly Matrix4x4 ToWorld;
            public readonly Material[] Materials;

            public Piece(Mesh mesh, Matrix4x4 toWorld, Material[] materials)
            {
                Mesh = mesh;
                ToWorld = toWorld;
                Materials = materials;
            }
        }

        private struct Mote
        {
            public Vector3 Position, Normal;
            public float Fade;
        }

        private const int MoteCount = 1100;
        private const int HazeEvery = 7;      // every nth mote is a large faint one: the "fog" in the cloud
        private const float MaxLifetime = 1.7f;
        private const float FullCutoff = 1.12f; // covers the shader's grain around the highest fade value

        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<GameObject> _bodies = new List<GameObject>();
        private readonly List<Mote> _motes = new List<Mote>(MoteCount);
        private ParticleSystem _particles;
        private Color _moteA, _moteB;
        private float _seconds, _time;
        private int _next;

        public void Play(List<Piece> pieces, Material dissolve, Material mote, Color glow, Color moteA, Color moteB, float seconds)
        {
            _seconds = seconds;
            _moteA = moteA;
            _moteB = moteB;

            var worlds = new List<Vector3[]>(pieces.Count);
            float low = float.MaxValue, high = float.MinValue;
            foreach (Piece piece in pieces)
            {
                Vector3[] points = piece.Mesh.vertices;
                for (int i = 0; i < points.Length; i++)
                {
                    points[i] = piece.ToWorld.MultiplyPoint3x4(points[i]);
                    low = Mathf.Min(low, points[i].y);
                    high = Mathf.Max(high, points[i].y);
                }
                worlds.Add(points);
            }

            var corners = new List<(int piece, int a, int b, int c)>();
            var areas = new List<float>();
            var normals = new List<Vector3[]>(pieces.Count);
            var fades = new List<Vector2[]>(pieces.Count);
            float total = 0f;
            for (int p = 0; p < pieces.Count; p++)
            {
                Mesh mesh = pieces[p].Mesh;
                Vector3[] points = worlds[p];
                Vector3[] facing = mesh.normals;
                if (facing.Length != points.Length) facing = new Vector3[points.Length];
                var fade = new Vector2[points.Length];
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 v = points[i];
                    float fromTop = 1f - Mathf.InverseLerp(low, high, v.y);
                    float noise = Mathf.Clamp01(Mathf.PerlinNoise(v.x * 1.7f + v.z * 0.9f, v.y * 1.7f - v.z * 1.1f));
                    fade[i] = new Vector2(fromTop * 0.65f + noise * 0.35f, 0f);
                    facing[i] = pieces[p].ToWorld.MultiplyVector(facing[i]).normalized;
                }

                // The copy is stored in world space, so its object sits at the origin.
                mesh.vertices = points;
                mesh.normals = facing;
                mesh.uv2 = fade;
                mesh.RecalculateBounds();
                _meshes.Add(mesh);
                normals.Add(facing);
                fades.Add(fade);
                CreateBody(mesh, pieces[p].Materials, dissolve, glow);

                int[] triangles = mesh.triangles;
                for (int t = 0; t + 2 < triangles.Length; t += 3)
                {
                    int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                    total += Vector3.Cross(points[b] - points[a], points[c] - points[a]).magnitude;
                    corners.Add((p, a, b, c));
                    areas.Add(total);
                }
            }

            // Spread motes evenly over the surface, whatever the size of the triangles.
            for (int i = 0; i < MoteCount && total > 0f; i++)
            {
                int index = areas.BinarySearch(Random.value * total);
                if (index < 0) index = ~index;
                var (p, a, b, c) = corners[Mathf.Min(index, corners.Count - 1)];
                float u = Random.value, v = Random.value;
                if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                float w = 1f - u - v;
                _motes.Add(new Mote
                {
                    Position = worlds[p][a] * w + worlds[p][b] * u + worlds[p][c] * v,
                    Normal = normals[p][a],
                    Fade = fades[p][a].x * w + fades[p][b].x * u + fades[p][c].x * v
                });
            }
            _motes.Sort((x, y) => x.Fade.CompareTo(y.Fade));
            CreateParticles(mote);
        }

        private void CreateBody(Mesh mesh, Material[] originals, Material dissolve, Color glow)
        {
            var body = new GameObject("Body");
            body.transform.SetParent(transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = body.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            var copies = new Material[mesh.subMeshCount];
            for (int i = 0; i < copies.Length; i++)
            {
                var copy = new Material(dissolve);
                Material source = originals.Length > 0 ? originals[Mathf.Min(i, originals.Length - 1)] : null;
                if (source != null)
                {
                    if (source.HasProperty("_BaseMap")) copy.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
                    if (source.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", source.GetColor("_BaseColor"));
                    bool glows = source.IsKeywordEnabled("_EMISSION") && source.HasProperty("_EmissionColor");
                    copy.SetColor("_EmissionColor", glows ? source.GetColor("_EmissionColor") : Color.black);
                    if (glows && source.HasProperty("_EmissionMap") && source.GetTexture("_EmissionMap") != null)
                        copy.SetTexture("_EmissionMap", source.GetTexture("_EmissionMap"));
                }
                copy.SetColor("_EdgeColor", glow);
                copy.SetFloat("_Cutoff", 0f);
                copies[i] = copy;
                _materials.Add(copy);
            }
            renderer.sharedMaterials = copies;
            _bodies.Add(body);
        }

        private void CreateParticles(Material mote)
        {
            var go = new GameObject("Motes");
            go.transform.SetParent(transform, false);
            _particles = go.AddComponent<ParticleSystem>();
            _particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = MoteCount * 2;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.16f; // they keep gathering speed upwards
            main.startSpeed = 0f;

            var emission = _particles.emission;
            emission.enabled = false;
            var shape = _particles.shape;
            shape.enabled = false;

            var swirl = _particles.noise;
            swirl.enabled = true;
            swirl.strength = 0.35f;
            swirl.frequency = 0.7f;
            swirl.scrollSpeed = 0.4f;

            var fade = _particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.55f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var size = _particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mote;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _particles.Play();
        }

        private void OnEnable()
        {
            GameEvents.RetryRequested += HandleRetry;
            GameEvents.StateChanged += HandleState;
        }

        private void OnDisable()
        {
            GameEvents.RetryRequested -= HandleRetry;
            GameEvents.StateChanged -= HandleState;
        }

        private void HandleRetry(RetryScope scope) => Destroy(gameObject);

        private void HandleState(GameState state)
        {
            if (state == GameState.Title || state == GameState.Dead) Destroy(gameObject);
        }

        private void Update()
        {
            if (_particles == null) return;
            _time += Time.deltaTime;
            float cutoff = Mathf.Clamp01(_time / _seconds) * FullCutoff;
            foreach (Material material in _materials) material.SetFloat("_Cutoff", cutoff);
            while (_next < _motes.Count && _motes[_next].Fade <= cutoff) Emit(_motes[_next], _next++);

            if (_time >= _seconds)
                foreach (GameObject body in _bodies) body.SetActive(false);
            if (_time >= _seconds + MaxLifetime + 0.1f) Destroy(gameObject);
        }

        private void Emit(Mote mote, int index)
        {
            bool haze = index % HazeEvery == 0;
            Color color = Color.Lerp(_moteA, _moteB, Random.value);
            if (haze) color.a = 0.22f;
            var particle = new ParticleSystem.EmitParams
            {
                position = mote.Position,
                velocity = mote.Normal * 0.25f + Random.insideUnitSphere * 0.2f + Vector3.up * Random.Range(0.9f, 2.3f),
                startColor = color,
                startSize = haze ? Random.Range(0.35f, 0.6f) : Random.Range(0.06f, 0.17f),
                startLifetime = Random.Range(0.8f, MaxLifetime),
                rotation = Random.Range(-20f, 20f)
            };
            _particles.Emit(particle, 1);
        }

        private void OnDestroy()
        {
            foreach (Material material in _materials) Destroy(material);
            foreach (Mesh mesh in _meshes) Destroy(mesh);
        }
    }
}
