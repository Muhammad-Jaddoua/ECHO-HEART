using System.Collections.Generic;
using Echoheart.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoheart.AI
{
    /// <summary>
    /// The ground reacting to one slam: boulders (stone), glacier spikes (ice), a split floor running with lava
    /// (fire) or a rippling field of stars (celestial). Bursts out from the middle, holds, then sinks and removes
    /// itself. Nothing here collides or deals damage.
    /// </summary>
    public sealed class ElementSlam : MonoBehaviour
    {
        private const float RiseSeconds = 0.16f;
        private const float HoldSeconds = 1.3f;
        private const float SinkSeconds = 0.9f;
        private const float WaveSeconds = 0.14f; // how long the shock takes to reach the edge

        private struct Riser
        {
            public Transform Body;
            public Vector3 Up, Down;
            public float Delay;
        }

        // A flat shape on the floor whose vertex colours are recomputed every frame.
        private sealed class Sheet
        {
            public Mesh Mesh;
            public Vector3[] Rest, Now;
            public Color[] Colors;
            public float[] Distance; // 0 at the centre, 1 at the rim
            public float[] Edge;     // 1 along the middle of the shape, 0 at its border
            public Color Tint;
        }

        private readonly List<Riser> _risers = new List<Riser>();
        private readonly List<Sheet> _cracks = new List<Sheet>();
        private readonly List<Object> _made = new List<Object>();
        private readonly System.Random _random = new System.Random();
        private Sheet _ripple;
        private BossElementEffects _look;
        private BossElement _element;
        private float _radius, _age;

        private float Next(float low, float high) => low + (float)_random.NextDouble() * (high - low);

        public void Begin(BossElementEffects look, float radius)
        {
            _look = look;
            _element = look.Element;
            _radius = radius;
            switch (_element)
            {
                case BossElement.Stone: BuildStone(); break;
                case BossElement.Ice: BuildIce(); break;
                case BossElement.Fire: BuildFire(); break;
                default: BuildCelestial(); break;
            }
            Animate();
        }

        // ---------------- elements ----------------

        private void BuildStone()
        {
            Material rock = ElementArt.Tinted(_look.Solid, new Color(0.34f, 0.31f, 0.28f), Color.black, _made);
            Material pale = ElementArt.Tinted(_look.Solid, new Color(0.50f, 0.45f, 0.37f), Color.black, _made);
            Cracks(11, 0.34f, new Color(0.05f, 0.035f, 0.025f, 0.85f), _look.Decal);
            // Small chips near the fist, great slabs wedged up around the rim.
            Ring(5, 0.28f, new Vector2(0.28f, 0.45f), rock, pale);
            Ring(10, 0.58f, new Vector2(0.45f, 0.75f), rock, pale);
            Ring(17, 0.92f, new Vector2(0.80f, 1.35f), rock, pale);
            Burst("Dust", _look.Puff, new Color(0.55f, 0.47f, 0.36f, 0.5f), new Color(0.40f, 0.34f, 0.27f, 0.35f),
                new Vector2(1.1f, 2.4f), new Vector2(0.7f, 1.3f), new Vector2(0.5f, 2f), -0.03f, 34, 0.85f);
            Burst("Debris", _look.Spark, new Color(0.45f, 0.38f, 0.28f), new Color(0.7f, 0.6f, 0.42f),
                new Vector2(0.07f, 0.16f), new Vector2(0.5f, 1f), new Vector2(3f, 7f), 1.6f, 60, 0.7f);
        }

        private void Ring(int count, float at, Vector2 size, Material dark, Material light)
        {
            float turn = Next(0f, 6.28f);
            for (int i = 0; i < count; i++)
            {
                float angle = turn + (i + Next(-0.3f, 0.3f)) / count * Mathf.PI * 2f;
                float distance = Mathf.Clamp01(at + Next(-0.09f, 0.08f));
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float s = Next(size.x, size.y);
                var scale = new Vector3(s * Next(0.7f, 1f), s * Next(1.1f, 1.8f), s * Next(0.6f, 0.9f));
                Quaternion lean = Quaternion.AngleAxis(Next(14f, 34f), Vector3.Cross(Vector3.up, outward)) *
                                  Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + Next(-30f, 30f), 0f);
                Mesh mesh = Keep(ElementArt.Rock(_random));
                Raise(ElementArt.Piece(transform, mesh, i % 3 == 0 ? light : dark, Vector3.zero, lean, scale).transform,
                    outward * (distance * _radius), scale.y * 0.28f, scale.y * 1.1f, distance);
            }
        }

        private void BuildIce()
        {
            Material ice = ElementArt.Tinted(_look.Solid, new Color(0.32f, 0.64f, 1f), new Color(0.02f, 0.15f, 0.42f), _made);
            Material bright = ElementArt.Tinted(_look.Solid, new Color(0.85f, 0.97f, 1f), new Color(0.40f, 0.90f, 1.25f), _made);
            Disc(new Color(0.78f, 0.90f, 1f, 0.55f), _look.Decal);
            Cracks(9, 0.10f, new Color(0.55f, 0.85f, 1f, 0.9f), _look.Glow);
            Spikes(6, 0.28f, new Vector2(0.5f, 0.9f), ice, bright);
            Spikes(11, 0.58f, new Vector2(0.8f, 1.4f), ice, bright);
            Spikes(18, 0.90f, new Vector2(1.3f, 2.5f), ice, bright);
            Burst("Frost mist", _look.Puff, new Color(0.82f, 0.93f, 1f, 0.4f), new Color(0.62f, 0.80f, 1f, 0.25f),
                new Vector2(1.2f, 2.6f), new Vector2(0.9f, 1.8f), new Vector2(0.3f, 1.4f), -0.02f, 30, 0.8f);
            Burst("Ice shards", _look.Spark, Color.white, new Color(0.45f, 0.85f, 1f),
                new Vector2(0.06f, 0.15f), new Vector2(0.5f, 1.1f), new Vector2(3f, 7f), 1.3f, 70, 0.8f);
        }

        private void Spikes(int count, float at, Vector2 height, Material body, Material bright)
        {
            float turn = Next(0f, 6.28f);
            for (int i = 0; i < count; i++)
            {
                float angle = turn + (i + Next(-0.35f, 0.35f)) / count * Mathf.PI * 2f;
                float distance = Mathf.Clamp01(at + Next(-0.1f, 0.08f));
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float tall = Next(height.x, height.y);
                // one tall point with a smaller one beside it, like broken glacier ice
                for (int part = 0; part < 2; part++)
                {
                    float h = part == 0 ? tall : tall * Next(0.4f, 0.65f);
                    var scale = new Vector3(h * 0.62f, h, h * 0.62f);
                    Quaternion lean = Quaternion.AngleAxis(Next(8f, 30f) + part * 18f, Vector3.Cross(Vector3.up, outward)) *
                                      Quaternion.Euler(0f, Next(0f, 360f), 0f);
                    Mesh mesh = Keep(ElementArt.Spike(_random, 5, 0.34f));
                    Vector3 offset = outward * (distance * _radius + part * 0.28f) + new Vector3(Next(-0.2f, 0.2f), 0f, Next(-0.2f, 0.2f)) * part;
                    Raise(ElementArt.Piece(transform, mesh, part == 0 && i % 4 == 0 ? bright : body, Vector3.zero, lean, scale).transform,
                        offset, -0.12f, h * 1.15f, distance);
                }
            }
        }

        private void BuildFire()
        {
            Material crust = ElementArt.Tinted(_look.Solid, new Color(0.045f, 0.028f, 0.026f), new Color(0.035f, 0.004f, 0f), _made);
            Disc(new Color(0.09f, 0.03f, 0.015f, 0.72f), _look.Decal);
            // Wide dark lips first, lava inside them.
            var random = _random.Next();
            Cracks(10, 0.62f, new Color(0.02f, 0.008f, 0.005f, 0.95f), _look.Decal, random, 0.035f);
            Cracks(10, 0.36f, new Color(1.7f, 0.24f, 0.01f, 1f), _look.Glow, random, 0.05f);
            Cracks(10, 0.14f, new Color(2.2f, 0.72f, 0.05f, 1f), _look.Glow, random, 0.065f);
            for (int i = 0; i < 20; i++)
            {
                float angle = (i + Next(-0.3f, 0.3f)) / 20f * Mathf.PI * 2f;
                float distance = Next(0.3f, 0.98f);
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float s = Mathf.Lerp(0.4f, 1.05f, distance) * Next(0.8f, 1.2f);
                Mesh mesh = Keep(ElementArt.Rock(_random));
                Quaternion tilt = Quaternion.AngleAxis(Next(8f, 24f), Vector3.Cross(Vector3.up, outward)) * Quaternion.Euler(0f, Next(0f, 360f), 0f);
                Raise(ElementArt.Piece(transform, mesh, crust, Vector3.zero, tilt, new Vector3(s, s * 0.55f, s)).transform,
                    outward * (distance * _radius), 0.04f, 0.5f, distance);
            }
            // a molten lip marks the edge of the hit area, even on ground that is already cracked and glowing
            Sheet lip = Radial(new Color(2.0f, 0.40f, 0.02f, 1f), _look.Glow, 0.07f);
            for (int i = 0; i < lip.Edge.Length; i++) lip.Edge[i] = lip.Distance[i] > 0.93f && lip.Distance[i] < 0.99f ? 1f : 0f;
            _cracks.Add(lip);
            Jet("Flames", new Color(1f, 0.40f, 0.04f), new Color(0.9f, 0.10f, 0.01f), new Vector2(0.25f, 0.7f),
                new Vector2(0.35f, 0.75f), new Vector2(0.8f, 2.4f), 110f, -0.25f);
            Burst("Embers", _look.Spark, new Color(1f, 0.52f, 0.08f), new Color(1f, 0.18f, 0.02f),
                new Vector2(0.05f, 0.12f), new Vector2(0.8f, 1.8f), new Vector2(2f, 6f), 0.5f, 90, 0.85f);
        }

        private void BuildCelestial()
        {
            _ripple = Radial(new Color(1f, 1f, 1f, 1f), _look.Glow, 0.07f);
            Jet("Fizz", new Color(1f, 0.96f, 0.72f), new Color(0.55f, 0.92f, 1f), new Vector2(0.07f, 0.22f),
                new Vector2(0.25f, 0.7f), new Vector2(0.4f, 2.2f), 220f, -0.05f);
            Jet("Violet motes", new Color(0.90f, 0.50f, 1f), new Color(0.50f, 0.45f, 1f), new Vector2(0.14f, 0.34f),
                new Vector2(0.7f, 1.4f), new Vector2(0.3f, 1.1f), 60f, -0.12f);
            Material star = ElementArt.Tinted(_look.Solid, new Color(1f, 0.90f, 0.55f), new Color(2.2f, 1.6f, 0.45f), _made);
            Material violet = ElementArt.Tinted(_look.Solid, new Color(0.75f, 0.55f, 1f), new Color(1.2f, 0.5f, 2.4f), _made);
            Mesh shape = Keep(ElementArt.Star());
            for (int i = 0; i < 18; i++)
            {
                float angle = (i + Next(-0.3f, 0.3f)) / 18f * Mathf.PI * 2f;
                float distance = Next(0.3f, 1f);
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float s = Mathf.Lerp(0.38f, 0.85f, distance) * Next(0.8f, 1.2f);
                Raise(ElementArt.Piece(transform, shape, i % 2 == 0 ? star : violet, Vector3.zero,
                        Quaternion.Euler(0f, Next(0f, 360f), Next(-20f, 20f)), Vector3.one * s).transform,
                    outward * (distance * _radius), Next(0.35f, 1.3f), 1.4f, distance);
            }
        }

        // ---------------- building blocks ----------------

        private Mesh Keep(Mesh mesh)
        {
            _made.Add(mesh);
            return mesh;
        }

        private float Floor(Vector3 local)
        {
            Vector3 world = transform.position + local;
            return Physics.Raycast(world + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 6f, 1 << Layers.Environment, QueryTriggerInteraction.Ignore)
                ? hit.point.y - transform.position.y
                : 0f;
        }

        private void Raise(Transform body, Vector3 flat, float height, float depth, float distance)
        {
            var up = new Vector3(flat.x, Floor(flat) + height, flat.z);
            _risers.Add(new Riser { Body = body, Up = up, Down = up + Vector3.down * depth, Delay = distance * WaveSeconds });
            body.localPosition = up + Vector3.down * depth;
        }

        private Sheet Build(string name, List<Vector3> vertices, List<float> distance, List<float> edge, List<int> triangles, Color tint, Material material)
        {
            var sheet = new Sheet
            {
                Mesh = Keep(new Mesh { name = name }),
                Rest = vertices.ToArray(),
                Now = vertices.ToArray(),
                Colors = new Color[vertices.Count],
                Distance = distance.ToArray(),
                Edge = edge.ToArray(),
                Tint = tint
            };
            sheet.Mesh.MarkDynamic();
            sheet.Mesh.SetVertices(vertices);
            sheet.Mesh.SetTriangles(triangles, 0);
            sheet.Mesh.bounds = new Bounds(Vector3.zero, new Vector3(_radius * 2.4f, 4f, _radius * 2.4f));
            var renderer = ElementArt.Piece(transform, sheet.Mesh, material, Vector3.zero, Quaternion.identity, Vector3.one).GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return sheet;
        }

        // Jagged lines running out from the centre. The same seed gives the same lines, so layers sit on each other.
        private void Cracks(int arms, float width, Color tint, Material material, int? seed = null, float lift = 0.05f)
        {
            var random = new System.Random(seed ?? _random.Next());
            float Roll(float low, float high) => low + (float)random.NextDouble() * (high - low);
            var vertices = new List<Vector3>();
            var distances = new List<float>();
            var edges = new List<float>();
            var triangles = new List<int>();

            void Line(Vector3 from, float heading, float length, float startWidth, float startDistance)
            {
                const float step = 0.55f;
                int steps = Mathf.Max(2, Mathf.CeilToInt(length / step));
                Vector3 point = from;
                int previous = -1;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    var direction = new Vector3(Mathf.Cos(heading), 0f, Mathf.Sin(heading));
                    var side = new Vector3(-direction.z, 0f, direction.x);
                    float half = startWidth * (1f - t * 0.85f) * 0.5f;
                    float distance = Mathf.Clamp01(startDistance + t * length / _radius);
                    float y = Floor(point) + lift;
                    int first = vertices.Count;
                    vertices.Add(new Vector3(point.x, y, point.z) - side * half);
                    vertices.Add(new Vector3(point.x, y, point.z));
                    vertices.Add(new Vector3(point.x, y, point.z) + side * half);
                    for (int k = 0; k < 3; k++) distances.Add(distance);
                    edges.Add(0.25f); edges.Add(1f); edges.Add(0.25f);
                    if (previous >= 0)
                        triangles.AddRange(new[]
                        {
                            previous, first, previous + 1, previous + 1, first, first + 1,
                            previous + 1, first + 1, previous + 2, previous + 2, first + 1, first + 2
                        });
                    previous = first;
                    heading += Roll(-0.55f, 0.55f);
                    point += direction * (length / steps);
                }
            }

            float turn = Roll(0f, 6.28f);
            for (int arm = 0; arm < arms; arm++)
            {
                float heading = turn + (arm + Roll(-0.3f, 0.3f)) / arms * Mathf.PI * 2f;
                float length = _radius * Roll(0.82f, 1f);
                Line(Vector3.zero, heading, length, width, 0f);
                float at = Roll(0.35f, 0.65f);
                var fork = new Vector3(Mathf.Cos(heading), 0f, Mathf.Sin(heading)) * (length * at);
                Line(fork, heading + (random.Next(2) == 0 ? 0.9f : -0.9f), length * (1f - at) * 0.8f, width * 0.6f, at);
            }
            _cracks.Add(Build("Cracks", vertices, distances, edges, triangles, tint, material));
        }

        private Sheet Radial(Color tint, Material material, float lift)
        {
            const int segments = 56, rings = 22;
            var vertices = new List<Vector3>();
            var distances = new List<float>();
            var edges = new List<float>();
            var triangles = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float d = r / (float)rings;
                for (int s = 0; s <= segments; s++)
                {
                    float angle = s / (float)segments * Mathf.PI * 2f;
                    var flat = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (d * _radius);
                    flat.y = Floor(flat) + lift;
                    vertices.Add(flat);
                    distances.Add(d);
                    edges.Add(Mathf.PerlinNoise(Mathf.Cos(angle) * 2f + 7f, Mathf.Sin(angle) * 2f + d * 5f));
                }
            }
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < segments; s++)
            {
                int i = r * (segments + 1) + s;
                triangles.AddRange(new[] { i, i + segments + 1, i + 1, i + 1, i + segments + 1, i + segments + 2 });
            }
            return Build("Disc", vertices, distances, edges, triangles, tint, material);
        }

        // A soft stain on the floor (scorch, frost) that fades toward the rim.
        private void Disc(Color tint, Material material)
        {
            Sheet disc = Radial(tint, material, 0.025f);
            for (int i = 0; i < disc.Edge.Length; i++)
                disc.Edge[i] = Mathf.Clamp01((1f - disc.Distance[i]) * 2.2f) * Mathf.Lerp(0.55f, 1f, disc.Edge[i]);
            _cracks.Add(disc);
        }

        private void Burst(string name, Material material, Color a, Color b, Vector2 size, Vector2 life, Vector2 speed,
            float gravity, int count, float spread)
        {
            if (material == null) return;
            ParticleSystem system = ElementArt.Particles(transform, name, material, a, b, size, life, speed, gravity, count);
            system.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            system.transform.localPosition = Vector3.up * 0.2f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = _radius * spread;
            // The circle emits outward along its plane; this lifts the pieces off the floor too.
            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.3f, gravity > 1f ? 2.5f : 1.1f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            system.Play();
            system.Emit(count);
        }

        // A steady fountain from the whole hit area for as long as the effect holds.
        private void Jet(string name, Color a, Color b, Vector2 size, Vector2 life, Vector2 speed, float rate, float gravity)
        {
            if (_look.Spark == null) return;
            ParticleSystem system = ElementArt.Particles(transform, name, _look.Spark, a, b, size, life, speed, gravity, 400);
            system.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            system.transform.localPosition = Vector3.up * 0.15f;
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.duration = HoldSeconds;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = _radius * 0.95f;
            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            main.startSpeed = 0f;
            system.Play();
        }

        // ---------------- animation ----------------

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age > RiseSeconds + HoldSeconds + SinkSeconds + 0.6f)
            {
                Destroy(gameObject);
                return;
            }
            Animate();
        }

        private void Animate()
        {
            float sink = Mathf.Clamp01((_age - RiseSeconds - HoldSeconds) / SinkSeconds);
            sink *= sink;

            for (int i = 0; i < _risers.Count; i++)
            {
                Riser riser = _risers[i];
                float t = Mathf.Clamp01((_age - riser.Delay) / RiseSeconds);
                // overshoot a little, then settle
                float s = t - 1f;
                float rise = 1f + s * s * (2.9f * s + 1.9f);
                Vector3 position = Vector3.LerpUnclamped(riser.Down, riser.Up, rise);
                position = Vector3.Lerp(position, riser.Down, sink);
                if (_element == BossElement.Celestial && t >= 1f)
                {
                    position.y += Mathf.Sin(_age * 7f + i * 1.9f) * 0.16f;
                    riser.Body.localRotation = Quaternion.Euler(0f, _age * 160f + i * 47f, 0f);
                }
                riser.Body.localPosition = position;
                if (riser.Body.gameObject.activeSelf != (sink < 0.995f && _age >= riser.Delay))
                    riser.Body.gameObject.SetActive(sink < 0.995f && _age >= riser.Delay);
            }

            float reach = Mathf.Clamp01(_age / (WaveSeconds + RiseSeconds));
            float fade = 1f - sink;
            foreach (Sheet sheet in _cracks)
            {
                for (int i = 0; i < sheet.Colors.Length; i++)
                {
                    Color color = sheet.Tint;
                    float shown = Mathf.Clamp01((reach * 1.15f - sheet.Distance[i]) * 8f);
                    if (_element == BossElement.Fire && sheet.Tint.r > 1f)
                    {
                        // bright pulses running outward, so the lava reads as flowing
                        float flow = 0.72f + 0.42f * Mathf.Sin(sheet.Distance[i] * 17f - _age * 9f);
                        color.r *= flow;
                        color.g *= flow * Mathf.Lerp(1f, 0.35f, sink);
                    }
                    color.a *= shown * fade * sheet.Edge[i];
                    sheet.Colors[i] = color;
                }
                sheet.Mesh.colors = sheet.Colors;
            }

            if (_ripple != null) Ripple(reach, fade);
        }

        // The floor wobbles in rings and shimmers between magenta and gold.
        private void Ripple(float reach, float fade)
        {
            for (int i = 0; i < _ripple.Colors.Length; i++)
            {
                float d = _ripple.Distance[i];
                float wave = Mathf.Sin(d * 19f - _age * 11f);
                float strength = Mathf.Clamp01(1f - d * 0.35f) * fade;
                _ripple.Now[i] = _ripple.Rest[i] + Vector3.up * ((wave * 0.5f + 0.5f) * 0.34f * strength);
                float crest = Mathf.Pow(Mathf.Clamp01(wave), 3f);
                Color color = Color.Lerp(new Color(1f, 0.16f, 0.78f), new Color(1f, 0.70f, 0.16f), Mathf.Clamp01((_ripple.Edge[i] - 0.3f) * 2.5f));
                color *= 0.45f + crest * 1.05f;
                color.a = (0.22f + 0.65f * crest + (d > 0.93f ? 0.5f : 0f)) * strength * Mathf.Clamp01((reach * 1.15f - d) * 8f);
                _ripple.Colors[i] = color;
            }
            _ripple.Mesh.vertices = _ripple.Now;
            _ripple.Mesh.colors = _ripple.Colors;
        }

        private void OnDestroy()
        {
            foreach (Object made in _made) Destroy(made);
        }
    }
}
