using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoheart.World
{
    /// <summary>Builds and drives the floating particles each mood lists. Their rate follows the mood's weight.</summary>
    public sealed class AtmosphereParticles : MonoBehaviour
    {
        private readonly Dictionary<MoodParticles, ParticleSystem> _systems = new Dictionary<MoodParticles, ParticleSystem>();

        public void Set(Vector3 focus, IReadOnlyDictionary<AtmosphereMood, float> weights)
        {
            foreach (KeyValuePair<AtmosphereMood, float> pair in weights)
            {
                foreach (MoodParticles layer in pair.Key.Particles)
                {
                    if (layer.Material == null) continue;
                    if (!_systems.TryGetValue(layer, out ParticleSystem system))
                    {
                        if (pair.Value <= 0.02f) continue;
                        system = Create(layer);
                        _systems[layer] = system;
                    }
                    system.transform.position = focus + Vector3.up * layer.Lift;
                    ParticleSystem.EmissionModule emission = system.emission;
                    emission.rateOverTime = layer.PerSecond * pair.Value;
                }
            }
        }

        private ParticleSystem Create(MoodParticles layer)
        {
            var go = new GameObject(layer.Name);
            go.transform.SetParent(transform, false);
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.CeilToInt(layer.PerSecond * layer.Lifetime.y) + 20;
            main.startLifetime = new ParticleSystem.MinMaxCurve(layer.Lifetime.x, layer.Lifetime.y);
            main.startSize = new ParticleSystem.MinMaxCurve(layer.Size.x, layer.Size.y);
            main.startSpeed = 0f;
            main.startColor = new ParticleSystem.MinMaxGradient(layer.ColorA, layer.ColorB);
            main.startRotation = layer.Spin > 0f ? new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f) : new ParticleSystem.MinMaxCurve(0f);

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = layer.Box;

            // All three axes need the same curve mode.
            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(layer.Velocity.x * 0.7f, layer.Velocity.x * 1.3f);
            velocity.y = new ParticleSystem.MinMaxCurve(layer.Velocity.y * 0.7f, layer.Velocity.y * 1.3f);
            velocity.z = new ParticleSystem.MinMaxCurve(layer.Velocity.z * 0.7f, layer.Velocity.z * 1.3f);

            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = layer.Turbulence > 0f;
            noise.strength = layer.Turbulence;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.2f;

            if (layer.Spin > 0f)
            {
                ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
                spin.enabled = true;
                spin.z = new ParticleSystem.MinMaxCurve(-layer.Spin * Mathf.Deg2Rad, layer.Spin * Mathf.Deg2Rad);
            }

            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = layer.Material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (layer.Stretch > 0f)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 1f + layer.Stretch;
                renderer.velocityScale = layer.Stretch * 0.05f;
            }
            system.Play();
            return system;
        }
    }
}
