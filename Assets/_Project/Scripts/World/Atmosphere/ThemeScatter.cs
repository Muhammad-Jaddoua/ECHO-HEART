using System.Collections.Generic;
using Echoheart.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoheart.World
{
    /// <summary>
    /// Stands a theme's landmarks on the ground inside its zone: lava spires, banners with torches, ice crystals or
    /// floating star crystals. Built in code when play starts; decoration only, with no collision.
    /// </summary>
    public sealed class ThemeScatter : MonoBehaviour
    {
        private enum Style { Spires, Banners, IceCrystals, StarCrystals }

        [SerializeField] private Style _style;
        [SerializeField] private Material _material;
        [SerializeField] private Material _glowMaterial;
        [SerializeField, Min(0)] private int _count = 26;
        [SerializeField, Min(1f)] private float _radius = 30f;
        [Tooltip("Nothing is placed this close to the centre, so the fight stays readable.")]
        [SerializeField, Min(0f)] private float _clearRadius = 7f;
        [SerializeField] private int _seed = 7;
        [Tooltip("Keeps this half-angle behind the zone (its -Z side) empty, so an entrance stays in view.")]
        [SerializeField, Range(0f, 180f)] private float _openBackDegrees;

        private readonly List<Object> _made = new List<Object>();
        private readonly List<(Transform body, Vector3 home, float phase)> _floating = new List<(Transform, Vector3, float)>();
        // The third array is a scratch buffer reused every frame: cloning the rest pose each frame allocated about 25 KB per frame.
        private readonly List<(Mesh mesh, Vector3[] rest, Vector3[] moved, float phase)> _cloth = new List<(Mesh, Vector3[], Vector3[], float)>();
        private System.Random _random;

        private float Next(float low, float high) => low + (float)_random.NextDouble() * (high - low);

        private void Start()
        {
            if (_material == null) return;
            _random = new System.Random(_seed);
            int placed = 0;
            for (int attempt = 0; attempt < _count * 6 && placed < _count; attempt++)
            {
                float angle = Next(0f, Mathf.PI * 2f);
                float distance = Mathf.Sqrt(Next(_clearRadius * _clearRadius, _radius * _radius));
                var out2d = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                if (Vector3.Angle(-transform.forward, out2d) < _openBackDegrees) continue;
                Vector3 above = transform.position + out2d * distance + Vector3.up * 25f;
                if (!Physics.Raycast(above, Vector3.down, out RaycastHit ground, 60f, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore)) continue;
                if (ground.normal.y < 0.85f) continue;
                Place(ground.point);
                placed++;
            }
        }

        private void Place(Vector3 at)
        {
            var root = new GameObject(_style + " prop").transform;
            root.SetParent(transform, true);
            root.SetPositionAndRotation(at, Quaternion.Euler(0f, Next(0f, 360f), 0f));
            switch (_style)
            {
                case Style.Spires:
                {
                    Material rock = Tinted(_material, new Color(0.10f, 0.07f, 0.07f), Color.black);
                    Material ember = Tinted(_material, new Color(0.2f, 0.04f, 0.0f), new Color(2.6f, 0.65f, 0.08f));
                    int shards = _random.Next(3, 6);
                    for (int i = 0; i < shards; i++)
                    {
                        float height = Next(1.0f, 4.2f) * (i == 0 ? 1.3f : 0.8f);
                        Shard(root, Crystal(height * 0.16f, height, 5, 0.05f), i % 3 == 2 ? ember : rock,
                            new Vector3(Next(-0.9f, 0.9f), -0.2f, Next(-0.9f, 0.9f)), Quaternion.Euler(Next(-22f, 22f), Next(0f, 360f), Next(-22f, 22f)));
                    }
                    break;
                }
                case Style.IceCrystals:
                {
                    Material ice = Tinted(_material, new Color(0.45f, 0.72f, 0.95f), new Color(0.05f, 0.20f, 0.36f));
                    Material bright = Tinted(_material, new Color(0.75f, 0.92f, 1f), new Color(0.35f, 0.85f, 1.2f));
                    int shards = _random.Next(4, 8);
                    for (int i = 0; i < shards; i++)
                    {
                        float height = Next(0.5f, 2.8f) * (i == 0 ? 1.5f : 0.8f);
                        Shard(root, Crystal(height * 0.14f, height, 6, 0.55f), i == 1 ? bright : ice,
                            new Vector3(Next(-0.7f, 0.7f), -0.15f, Next(-0.7f, 0.7f)), Quaternion.Euler(Next(-30f, 30f), Next(0f, 360f), Next(-30f, 30f)));
                    }
                    break;
                }
                case Style.StarCrystals:
                {
                    bool violet = _random.Next(2) == 0;
                    Material glow = Tinted(_material, violet ? new Color(0.5f, 0.3f, 0.9f) : new Color(0.3f, 0.65f, 0.9f),
                        violet ? new Color(0.9f, 0.35f, 2.2f) : new Color(0.25f, 1.1f, 2.0f));
                    Material stone = Tinted(_material, new Color(0.16f, 0.14f, 0.30f), Color.black);
                    Shard(root, Crystal(0.55f, 0.9f, 6, 0.3f), stone, new Vector3(0f, -0.25f, 0f), Quaternion.identity);
                    float height = Next(0.8f, 2.0f);
                    Transform crystal = Shard(root, Crystal(height * 0.2f, height, 4, 1f), glow,
                        new Vector3(0f, Next(1.4f, 3.4f), 0f), Quaternion.identity);
                    _floating.Add((crystal, crystal.localPosition, Next(0f, 6f)));
                    break;
                }
                case Style.Banners:
                {
                    Material wood = Tinted(_material, new Color(0.16f, 0.10f, 0.06f), Color.black);
                    bool torch = _random.Next(3) == 0;
                    float height = torch ? 2.0f : Next(4.2f, 5.4f);
                    Shard(root, Crystal(0.12f, height, 6, 0.02f), wood, Vector3.zero, Quaternion.identity);
                    if (torch)
                    {
                        Flame(root, new Vector3(0f, height + 0.05f, 0f));
                        break;
                    }
                    Material cloth = Tinted(_material, _random.Next(2) == 0 ? new Color(0.85f, 0.05f, 0.04f) : new Color(0.08f, 0.20f, 0.70f),
                        new Color(0.07f, 0.01f, 0.015f));
                    Material gold = Tinted(_material, new Color(0.85f, 0.62f, 0.20f), new Color(0.25f, 0.16f, 0.02f));
                    Shard(root, Crystal(0.14f, 0.34f, 4, 1f), gold, new Vector3(0f, height - 0.1f, 0f), Quaternion.identity);
                    Mesh sheet = Sheet(1.5f, 2.7f);
                    Shard(root, sheet, cloth, new Vector3(0.08f, height - 0.2f, 0f), Quaternion.identity);
                    Vector3[] rest = sheet.vertices;
                    _cloth.Add((sheet, rest, new Vector3[rest.Length], Next(0f, 6f)));
                    break;
                }
            }
        }

        private Material Tinted(Material source, Color color, Color emission)
        {
            var material = new Material(source);
            material.SetColor("_BaseColor", color);
            material.SetColor("_EmissionColor", emission);
            _made.Add(material);
            return material;
        }

        private Transform Shard(Transform parent, Mesh mesh, Material material, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        // A faceted spike from the origin upward. point = 0 gives a sharp spire, 1 a double-ended gem.
        private Mesh Crystal(float radius, float height, int sides, float point)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                int first = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
            }
            var bottom = new Vector3(0f, 0f, 0f);
            var top = new Vector3(Next(-0.1f, 0.1f) * radius, height, Next(-0.1f, 0.1f) * radius);
            float shoulder = Mathf.Lerp(0.05f, 0.72f, point);
            float foot = Mathf.Lerp(0f, 0.25f, point);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i / (float)sides * Mathf.PI * 2f, a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 l0 = d0 * radius + Vector3.up * (height * foot), l1 = d1 * radius + Vector3.up * (height * foot);
                Vector3 u0 = d0 * (radius * Mathf.Lerp(0.55f, 0.9f, point)) + Vector3.up * (height * shoulder);
                Vector3 u1 = d1 * (radius * Mathf.Lerp(0.55f, 0.9f, point)) + Vector3.up * (height * shoulder);
                Face(bottom, l0, l1);
                Face(l0, u0, u1);
                Face(l0, u1, l1);
                Face(u0, top, u1);
            }
            var mesh = new Mesh { name = "Crystal" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            _made.Add(mesh);
            return mesh;
        }

        // A hanging cloth with a notched tail, drawn on both sides.
        private Mesh Sheet(float width, float drop)
        {
            const int columns = 6, rows = 8;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int side = 0; side < 2; side++)
            {
                int first = vertices.Count;
                for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    float u = x / (float)columns, v = y / (float)rows;
                    float notch = v > 0.99f ? Mathf.Abs(u - 0.5f) * 0.7f - 0.2f : 0f;
                    vertices.Add(new Vector3(u * width, -v * drop - notch, side * 0.004f));
                }
                for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    int i = first + y * (columns + 1) + x;
                    int[] quad = { i, i + 1, i + columns + 1, i + 1, i + columns + 2, i + columns + 1 };
                    if (side == 1) System.Array.Reverse(quad);
                    triangles.AddRange(quad);
                }
            }
            var mesh = new Mesh { name = "Banner" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.MarkDynamic();
            _made.Add(mesh);
            return mesh;
        }

        private void Flame(Transform parent, Vector3 at)
        {
            if (_glowMaterial == null) return;
            var go = new GameObject("Torch flame");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.62f, 0.15f), new Color(1f, 0.28f, 0.05f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 22f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;
            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = 1.1f;
            velocity.x = 0f;
            velocity.z = 0f;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _glowMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            system.Play();
        }

        private void Update()
        {
            float time = Time.time;
            foreach ((Transform body, Vector3 home, float phase) in _floating)
            {
                body.localPosition = home + Vector3.up * (Mathf.Sin(time * 0.8f + phase) * 0.28f);
                body.localRotation = Quaternion.Euler(0f, time * 18f + phase * 60f, 0f);
            }
            foreach ((Mesh mesh, Vector3[] rest, Vector3[] moved, float phase) in _cloth)
            {
                for (int i = 0; i < moved.Length; i++)
                {
                    Vector3 v = rest[i];
                    v.z += Mathf.Sin(time * 2.6f + phase + v.x * 3.5f + v.y * 1.3f) * 0.16f * (v.x * 0.8f - v.y * 0.15f);
                    moved[i] = v;
                }
                mesh.SetVertices(moved);
            }
        }

        private void OnDestroy()
        {
            foreach (Object made in _made) Destroy(made);
        }
    }
}
