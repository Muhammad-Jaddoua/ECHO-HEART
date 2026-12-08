using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoheart.AI
{
    /// <summary>The shapes and particles the elemental boss effects are made of. All built in code; no model files.</summary>
    internal static class ElementArt
    {
        /// <summary>A lumpy faceted boulder about one unit across.</summary>
        public static Mesh Rock(System.Random random)
        {
            const float t = 1.618034f;
            Vector3[] corners =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < corners.Length; i++)
                corners[i] = corners[i].normalized * Mathf.Lerp(0.34f, 0.66f, (float)random.NextDouble());
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            var vertices = new List<Vector3>(faces.Length);
            foreach (int face in faces) vertices.Add(corners[face]);
            return Flat("Rock", vertices);
        }

        /// <summary>A pointed crystal standing on the origin, one unit tall.</summary>
        public static Mesh Spike(System.Random random, int sides, float width)
        {
            var vertices = new List<Vector3>();
            var tip = new Vector3(((float)random.NextDouble() - 0.5f) * width, 1f, ((float)random.NextDouble() - 0.5f) * width);
            var rim = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i / (float)sides * Mathf.PI * 2f;
                float radius = width * Mathf.Lerp(0.7f, 1.15f, (float)random.NextDouble());
                rim[i] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Lerp(0.15f, 0.4f, (float)random.NextDouble()), Mathf.Sin(angle) * radius);
            }
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = rim[i], b = rim[(i + 1) % sides];
                var footA = new Vector3(a.x * 0.8f, 0f, a.z * 0.8f);
                var footB = new Vector3(b.x * 0.8f, 0f, b.z * 0.8f);
                vertices.Add(a); vertices.Add(tip); vertices.Add(b);
                vertices.Add(footA); vertices.Add(a); vertices.Add(b);
                vertices.Add(footA); vertices.Add(b); vertices.Add(footB);
            }
            return Flat("Spike", vertices);
        }

        /// <summary>A five-pointed star with some depth, one unit across.</summary>
        public static Mesh Star()
        {
            var vertices = new List<Vector3>();
            var rim = new Vector3[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = i / 10f * Mathf.PI * 2f + Mathf.PI / 2f;
                float radius = i % 2 == 0 ? 0.5f : 0.2f;
                rim[i] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            }
            for (int i = 0; i < 10; i++)
            {
                Vector3 a = rim[i], b = rim[(i + 1) % 10];
                vertices.Add(new Vector3(0f, 0f, -0.16f)); vertices.Add(b); vertices.Add(a);
                vertices.Add(new Vector3(0f, 0f, 0.16f)); vertices.Add(a); vertices.Add(b);
            }
            return Flat("Star", vertices);
        }

        private static Mesh Flat(string name, List<Vector3> vertices)
        {
            var triangles = new int[vertices.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static GameObject Piece(Transform parent, Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return go;
        }

        public static Material Tinted(Material source, Color color, Color emission, List<Object> made)
        {
            var material = new Material(source);
            material.SetColor("_BaseColor", color);
            material.SetColor("_EmissionColor", emission);
            made.Add(material);
            return material;
        }

        /// <summary>A particle system that is set up but not playing, so the caller can add bursts or a rate first.</summary>
        public static ParticleSystem Particles(Transform parent, string name, Material material, Color colorA, Color colorB,
            Vector2 size, Vector2 life, Vector2 speed, float gravity, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.gravityModifier = gravity;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.SizeOverLifetimeModule shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }
    }
}
