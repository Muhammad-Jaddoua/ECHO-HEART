using System.Collections.Generic;
using Echoheart.AI;
using Echoheart.Audio;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoheart.World
{
    /// <summary>
    /// One guardian's echo as an object in the world: a pointed heart-chamber crystal dressed in its guardian's
    /// element, using the same shapes, materials and particles as that guardian's attacks. Built in code.
    /// "Alive" is the restored look: brighter, busier and lit. A dropped echo rises where the guardian fell and then
    /// flies into the player; it is decoration only, the echo is already counted.
    /// </summary>
    public sealed class Merged4Echo : MonoBehaviour
    {
        private const float WaitSeconds = 0.7f, RiseSeconds = 1.1f, HoverSeconds = 2.4f, FlySeconds = 0.8f;
        private const float DropScale = 1.5f;
        // The picked sound reaches its chime this far in, so it starts early enough to land as the echo arrives.
        private const float ChimeAt = 1.38f;

        private static readonly Color[] Glow =
        {
            new Color(1f, 0.72f, 0.28f), new Color(1f, 0.34f, 0.05f), new Color(0.42f, 0.84f, 1f), new Color(0.76f, 0.5f, 1f)
        };

        private readonly List<Object> _made = new List<Object>();
        private readonly List<Transform> _rings = new List<Transform>();
        private readonly List<Transform> _orbiters = new List<Transform>();
        private System.Random _random;
        private BossElementEffects _look;
        private Transform _body, _follow;
        private Vector3 _from;
        private float _age, _spin = 35f;
        private AudioClip _get;
        private bool _dropping, _resting;

        /// <summary>Stands an echo at a point, about one unit tall at scale one.</summary>
        public static Merged4Echo Build(int index, Vector3 position, bool alive, Transform parent = null)
        {
            BossElementEffects look = Materials();
            if (look == null) return null;
            var go = new GameObject(new[] { "Stone", "Cinder", "Frost", "Aether" }[index] + " echo");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var echo = go.AddComponent<Merged4Echo>();
            echo.Assemble(index, alive, look);
            return echo;
        }

        /// <summary>The reward moment: the echo rises from where the guardian fell, then flies to the player.</summary>
        public static void Drop(int index, Transform guardian, Transform player, AudioClip get = null)
        {
            if (guardian == null || player == null) return;
            Merged4Echo echo = Build(index, guardian.position + Vector3.up * 0.6f, true);
            if (echo == null) return;
            echo._dropping = true;
            echo._follow = player;
            echo._get = get;
            echo._from = echo.transform.position;
            echo.transform.localScale = Vector3.zero;
        }

        /// <summary>Holds the echo still, facing out, as when it is seated in the lake gate.</summary>
        public void Rest()
        {
            _resting = true;
            _spin = 0f;
            _body.localRotation = Quaternion.identity;
            _body.localPosition = Vector3.zero;
            var light = GetComponentInChildren<Light>();
            if (light != null) { light.intensity = 0.9f; light.range = 4f; }
        }

        private static BossElementEffects Materials()
        {
            foreach (var look in FindObjectsByType<BossElementEffects>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (look.Solid != null && look.Spark != null && look.Puff != null) return look;
            return null;
        }

        private void Update()
        {
            _body.Rotate(0f, _spin * Time.deltaTime, 0f, Space.Self);
            if (!_resting) _body.localPosition = Vector3.up * (Mathf.Sin(Time.time * 1.7f) * 0.05f);
            for (int i = 0; i < _rings.Count; i++) _rings[i].Rotate(0f, (i % 2 == 0 ? 70f : -52f) * Time.deltaTime, 0f, Space.Self);
            for (int i = 0; i < _orbiters.Count; i++)
            {
                float angle = Time.time * 1.4f + i * Mathf.PI * 2f / _orbiters.Count;
                _orbiters[i].localPosition = new Vector3(Mathf.Cos(angle) * 0.68f, Mathf.Sin(angle * 2f) * 0.22f, Mathf.Sin(angle) * 0.68f);
                _orbiters[i].Rotate(0f, 160f * Time.deltaTime, 0f, Space.Self);
            }
            if (_dropping) Travel();
        }

        private void Travel()
        {
            _age += Time.deltaTime;
            Vector3 top = _from + Vector3.up * 2.1f;
            if (_get != null && _age >= WaitSeconds + RiseSeconds + HoverSeconds + FlySeconds - ChimeAt) { Sound(_get); _get = null; }
            if (_age < WaitSeconds) return;
            float t = _age - WaitSeconds;
            if (t < RiseSeconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / RiseSeconds);
                transform.position = Vector3.Lerp(_from, top, k);
                transform.localScale = Vector3.one * (DropScale * k);
                return;
            }
            t -= RiseSeconds;
            if (t < HoverSeconds) { transform.position = top; transform.localScale = Vector3.one * DropScale; return; }
            t -= HoverSeconds;
            if (_follow == null || t >= FlySeconds) { Destroy(gameObject); return; }
            float fly = t / FlySeconds;
            Vector3 chest = _follow.position + Vector3.up * 0.9f;
            transform.position = Vector3.Lerp(top, chest, fly * fly) + Vector3.up * (Mathf.Sin(fly * Mathf.PI) * 0.9f);
            transform.localScale = Vector3.one * (DropScale * (1f - fly * 0.85f));
        }

        // On its own object, because the echo disappears into the player while the chime is still ringing.
        private static void Sound(AudioClip clip)
        {
            var audio = FindFirstObjectByType<WorldAudioV15>();
            var voice = new GameObject("Echo sound").AddComponent<AudioSource>();
            voice.spatialBlend = 0f;
            voice.volume = 0.85f * (audio != null ? audio.SfxVolume : 1f);
            voice.clip = clip;
            voice.Play();
            Destroy(voice.gameObject, clip.length + 0.2f);
        }

        private void OnDestroy()
        {
            foreach (Object made in _made) if (made != null) Destroy(made);
        }

        // ---------------- shapes ----------------

        private float Next(float low, float high) => low + (float)_random.NextDouble() * (high - low);

        private Material Paint(Color color, Color emission) => ElementArt.Tinted(_look.Solid, color, emission, _made);

        private Mesh Keep(Mesh mesh) { _made.Add(mesh); return mesh; }

        private GameObject Part(Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale) =>
            ElementArt.Piece(_body, mesh, material, position, rotation, scale);

        // Half width of the chamber crystal at each height: a point below, broad shoulders, a narrow crown.
        private static readonly Vector2[] Profile =
        {
            new Vector2(-0.62f, 0.01f), new Vector2(-0.36f, 0.22f), new Vector2(-0.06f, 0.37f),
            new Vector2(0.22f, 0.4f), new Vector2(0.42f, 0.28f), new Vector2(0.5f, 0.12f)
        };

        private Mesh Chamber(float swell)
        {
            const int sides = 8;
            var rings = new Vector3[Profile.Length, sides];
            for (int r = 0; r < Profile.Length; r++)
                for (int s = 0; s < sides; s++)
                {
                    float angle = (s + (r % 2) * 0.5f) / sides * Mathf.PI * 2f;
                    float wide = Profile[r].y * swell * Next(0.9f, 1.1f);
                    rings[r, s] = new Vector3(Mathf.Cos(angle) * wide, Profile[r].x * swell, Mathf.Sin(angle) * wide * 0.7f);
                }
            var vertices = new List<Vector3>();
            for (int r = 0; r < Profile.Length - 1; r++)
                for (int s = 0; s < sides; s++)
                {
                    Vector3 a = rings[r, s], b = rings[r, (s + 1) % sides], c = rings[r + 1, s], d = rings[r + 1, (s + 1) % sides];
                    vertices.Add(a); vertices.Add(c); vertices.Add(b);
                    vertices.Add(b); vertices.Add(c); vertices.Add(d);
                }
            var crown = new Vector3(0f, Profile[Profile.Length - 1].x * swell - 0.07f, 0f);
            for (int s = 0; s < sides; s++)
            {
                vertices.Add(crown); vertices.Add(rings[Profile.Length - 1, (s + 1) % sides]); vertices.Add(rings[Profile.Length - 1, s]);
            }
            var triangles = new int[vertices.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh { name = "Chamber" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Keep(mesh);
        }

        private static float WidthAt(float y)
        {
            for (int i = 1; i < Profile.Length; i++)
                if (y <= Profile[i].x) return Mathf.Lerp(Profile[i - 1].y, Profile[i].y, Mathf.InverseLerp(Profile[i - 1].x, Profile[i].x, y));
            return Profile[Profile.Length - 1].y;
        }

        // Slabs fitted over the crystal, leaving gaps for its light to show through.
        private void Shell(Material dark, Material light, float size)
        {
            float[] heights = { -0.34f, -0.08f, 0.18f, 0.39f };
            int[] counts = { 4, 6, 6, 5 };
            for (int r = 0; r < heights.Length; r++)
                for (int i = 0; i < counts[r]; i++)
                {
                    float angle = (i + r * 0.37f) / counts[r] * Mathf.PI * 2f;
                    float wide = WidthAt(heights[r]);
                    var position = new Vector3(Mathf.Cos(angle) * wide, heights[r], Mathf.Sin(angle) * wide * 0.7f);
                    float s = size * Next(0.85f, 1.15f);
                    Part(Keep(ElementArt.Rock(_random)), (i + r) % 3 == 0 ? light : dark, position,
                        Quaternion.Euler(Next(-20f, 20f), -angle * Mathf.Rad2Deg + 90f, Next(-20f, 20f)), new Vector3(s, s * 0.95f, s * 0.55f));
                }
        }

        private Mesh Ring(float radius, float thick)
        {
            const int around = 40, across = 5;
            var vertices = new Vector3[around * across];
            var triangles = new List<int>();
            for (int a = 0; a < around; a++)
                for (int c = 0; c < across; c++)
                {
                    float u = a * Mathf.PI * 2f / around, v = c * Mathf.PI * 2f / across;
                    float r = radius + Mathf.Cos(v) * thick;
                    vertices[a * across + c] = new Vector3(Mathf.Cos(u) * r, Mathf.Sin(v) * thick, Mathf.Sin(u) * r);
                    int i = a * across + c, j = ((a + 1) % around) * across + c;
                    int k = a * across + (c + 1) % across, l = ((a + 1) % around) * across + (c + 1) % across;
                    triangles.AddRange(new[] { i, k, j, j, k, l });
                }
            var mesh = new Mesh { name = "Ring" };
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Keep(mesh);
        }

        private void Motes(string name, Material material, Color a, Color b, Vector2 size, float gravity, float rate, float speed)
        {
            ParticleSystem system = ElementArt.Particles(transform, name, material, a, b, size, new Vector2(0.7f, 1.5f),
                new Vector2(speed * 0.4f, speed), gravity, 120);
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.5f;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;
            system.Play();
        }

        private void Assemble(int index, bool alive, BossElementEffects look)
        {
            _look = look;
            _random = new System.Random(41 + index);
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            _spin = alive ? 55f : 30f;
            float shine = alive ? 1f : 0.28f;
            float busy = alive ? 1f : 0.2f;

            switch (index)
            {
                case 0: // Stone: weathered slabs around warm gold light, wearing the knight's helm.
                {
                    Part(Chamber(0.86f), Paint(new Color(1f, 0.74f, 0.3f), new Color(2.4f, 1.35f, 0.3f) * shine), Vector3.zero, Quaternion.identity, Vector3.one);
                    Material rock = Paint(new Color(0.34f, 0.3f, 0.26f), Color.black);
                    Material pale = Paint(new Color(0.52f, 0.46f, 0.36f), new Color(0.12f, 0.08f, 0.02f) * shine);
                    Shell(rock, pale, 0.34f);
                    Material helm = Paint(new Color(0.72f, 0.62f, 0.42f), new Color(0.22f, 0.15f, 0.04f) * shine);
                    Material eyes = Paint(new Color(1f, 0.82f, 0.4f), new Color(3f, 1.8f, 0.4f) * shine);
                    Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                    for (int face = -1; face <= 1; face += 2)
                    {
                        Quaternion turn = Quaternion.Euler(0f, face > 0 ? 180f : 0f, 0f);
                        Vector3 at = new Vector3(0f, 0.08f, face * 0.37f);
                        Part(Keep(ElementArt.Spike(_random, 6, 0.62f)), helm, at + Vector3.up * 0.08f, turn, new Vector3(0.28f, 0.28f, 0.2f));
                        Part(cube, helm, at + Vector3.up * 0.07f, turn, new Vector3(0.3f, 0.07f, 0.09f));
                        Part(cube, helm, at + new Vector3(-0.1f, -0.06f, 0f), turn * Quaternion.Euler(0f, 0f, 8f), new Vector3(0.09f, 0.2f, 0.08f));
                        Part(cube, helm, at + new Vector3(0.1f, -0.06f, 0f), turn * Quaternion.Euler(0f, 0f, -8f), new Vector3(0.09f, 0.2f, 0.08f));
                        Part(cube, helm, at + new Vector3(0f, -0.01f, face * 0.02f), turn, new Vector3(0.045f, 0.2f, 0.07f));
                        Part(cube, eyes, at + new Vector3(0f, 0.02f, -face * 0.005f), turn, new Vector3(0.2f, 0.045f, 0.05f));
                    }
                    Motes("Dust", look.Spark, new Color(1f, 0.82f, 0.45f), new Color(0.7f, 0.6f, 0.42f), new Vector2(0.04f, 0.09f), -0.02f, 16f * busy, 0.4f);
                    break;
                }
                case 1: // Cinder: black crust split over lava, throwing flame and embers.
                {
                    Part(Chamber(0.9f), Paint(new Color(1f, 0.3f, 0.03f), new Color(3.2f, 0.62f, 0.03f) * (alive ? 1f : 0.35f)), Vector3.zero, Quaternion.identity, Vector3.one);
                    Material crust = Paint(new Color(0.07f, 0.04f, 0.04f), new Color(0.05f, 0.006f, 0f));
                    Material hot = Paint(new Color(0.16f, 0.05f, 0.035f), new Color(0.35f, 0.04f, 0f) * shine);
                    Shell(crust, hot, 0.3f);
                    Motes("Flames", look.Puff, new Color(1f, 0.4f, 0.04f, 0.55f), new Color(0.9f, 0.1f, 0.01f, 0.35f), new Vector2(0.18f, 0.42f), -0.22f, 26f * busy, 0.3f);
                    Motes("Embers", look.Spark, new Color(1f, 0.52f, 0.08f), new Color(1f, 0.18f, 0.02f), new Vector2(0.04f, 0.09f), -0.12f, 28f * busy, 0.9f);
                    break;
                }
                case 2: // Frost: a core of glacier ice bristling with broken points.
                {
                    Material ice = Paint(new Color(0.32f, 0.64f, 1f), new Color(0.02f, 0.15f, 0.42f) * (alive ? 2.2f : 1f));
                    Material bright = Paint(new Color(0.85f, 0.97f, 1f), new Color(0.4f, 0.9f, 1.25f) * (alive ? 1.5f : 0.3f));
                    Part(Chamber(1f), ice, Vector3.zero, Quaternion.identity, Vector3.one);
                    for (int i = 0; i < 16; i++)
                    {
                        float angle = i * 2.4f;
                        float y = Mathf.Lerp(-0.3f, 0.4f, (i % 8) / 7f);
                        var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                        var at = new Vector3(outward.x * WidthAt(y) * 0.8f, y, outward.z * WidthAt(y) * 0.55f);
                        float tall = Next(0.24f, 0.46f);
                        Part(Keep(ElementArt.Spike(_random, 5, 0.34f)), i % 3 == 0 ? bright : ice, at,
                            Quaternion.FromToRotation(Vector3.up, (outward * 0.65f + Vector3.up * (y > 0f ? 0.8f : 0.25f)).normalized),
                            new Vector3(tall * 0.55f, tall, tall * 0.55f));
                    }
                    Motes("Frost mist", look.Puff, new Color(0.82f, 0.93f, 1f, 0.3f), new Color(0.62f, 0.8f, 1f, 0.18f), new Vector2(0.25f, 0.55f), 0.03f, 12f * busy, 0.2f);
                    Motes("Ice shards", look.Spark, Color.white, new Color(0.45f, 0.85f, 1f), new Vector2(0.03f, 0.08f), 0.05f, 22f * busy, 0.5f);
                    break;
                }
                default: // Aether: a violet gem held in golden orbits with small stars.
                {
                    Material gem = Paint(new Color(0.5f, 0.24f, 0.9f), new Color(0.34f, 0.08f, 0.95f) * (alive ? 1.05f : 0.4f));
                    Material gold = Paint(new Color(1f, 0.83f, 0.42f), new Color(2f, 1.35f, 0.35f) * shine);
                    Part(Chamber(0.96f), gem, Vector3.zero, Quaternion.identity, Vector3.one);
                    Vector3[] tilts = { new Vector3(18f, 0f, 14f), new Vector3(-26f, 0f, -20f) };
                    for (int i = 0; i < tilts.Length; i++)
                    {
                        var axis = new GameObject("Orbit").transform;
                        axis.SetParent(transform, false);
                        axis.localRotation = Quaternion.Euler(tilts[i]);
                        _rings.Add(ElementArt.Piece(axis, Ring(0.55f + i * 0.07f, 0.018f), gold, Vector3.zero, Quaternion.identity, Vector3.one).transform);
                    }
                    Mesh star = Keep(ElementArt.Star());
                    for (int i = 0; i < 4; i++)
                        _orbiters.Add(ElementArt.Piece(transform, star, gold, Vector3.zero, Quaternion.identity, Vector3.one * (alive ? 0.17f : 0.1f)).transform);
                    Motes("Violet motes", look.Spark, new Color(0.9f, 0.5f, 1f), new Color(0.5f, 0.45f, 1f), new Vector2(0.05f, 0.11f), -0.03f, 24f * busy, 0.45f);
                    Motes("Star fizz", look.Spark, new Color(1f, 0.96f, 0.72f), new Color(0.55f, 0.92f, 1f), new Vector2(0.03f, 0.07f), 0f, 14f * busy, 0.7f);
                    break;
                }
            }

            foreach (var renderer in GetComponentsInChildren<MeshRenderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (!alive) return;
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.type = LightType.Point;
            light.color = Glow[index];
            light.range = 7f;
            light.intensity = 3f;
        }
    }
}
