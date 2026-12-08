using System.Collections.Generic;
using Echoheart.Combat;
using UnityEngine;

namespace Echoheart.AI
{
    /// <summary>
    /// Sits on a boss projectile prefab. If whoever fired it has an element, the plain ball is replaced by a boulder,
    /// fireball, ice shard or star with a matching trail and a burst where it ends. Flight and damage are untouched.
    /// </summary>
    [RequireComponent(typeof(Projectile))]
    public sealed class ElementProjectileLook : MonoBehaviour
    {
        private readonly List<Object> _made = new List<Object>();
        private Transform _body;
        private Vector3 _spin;
        private BossElementEffects _look;
        private Color _sparkA, _sparkB;

        // Start, not Awake: the projectile learns its owner in Launch, right after being created.
        private void Start()
        {
            GameObject owner = GetComponent<Projectile>().Owner;
            if (owner == null || !owner.TryGetComponent(out _look) || _look.Solid == null || _look.Spark == null) return;

            foreach (Renderer renderer in GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            _body = new GameObject("Element body").transform;
            _body.SetParent(transform, false);
            // Cancel any scale on the prefab root so every element is the size it is built at.
            Vector3 scale = transform.lossyScale;
            _body.localScale = new Vector3(1f / Mathf.Max(0.01f, scale.x), 1f / Mathf.Max(0.01f, scale.y), 1f / Mathf.Max(0.01f, scale.z));

            switch (_look.Element)
            {
                case BossElement.Stone: Stone(); break;
                case BossElement.Fire: Fire(); break;
                case BossElement.Ice: Ice(); break;
                default: Star(); break;
            }
        }

        private Mesh Keep(Mesh mesh)
        {
            _made.Add(mesh);
            return mesh;
        }

        private void Part(Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale) =>
            ElementArt.Piece(_body, mesh, material, position, rotation, scale);

        private void Stone()
        {
            var random = new System.Random();
            Material rock = ElementArt.Tinted(_look.Solid, new Color(0.38f, 0.33f, 0.28f), Color.black, _made);
            Material pale = ElementArt.Tinted(_look.Solid, new Color(0.60f, 0.52f, 0.38f), new Color(0.10f, 0.06f, 0f), _made);
            Part(Keep(ElementArt.Rock(random)), rock, Vector3.zero, Quaternion.identity, Vector3.one * 0.95f);
            for (int i = 0; i < 4; i++)
                Part(Keep(ElementArt.Rock(random)), pale, Quaternion.Euler(i * 70f, i * 95f, 0f) * Vector3.forward * 0.58f,
                    Quaternion.Euler(i * 40f, i * 80f, 0f), Vector3.one * 0.24f);
            _spin = new Vector3(310f, 140f, 60f);
            Trail("Dust trail", _look.Puff, new Color(0.55f, 0.47f, 0.36f, 0.45f), new Color(0.38f, 0.32f, 0.25f, 0.3f),
                new Vector2(0.4f, 0.8f), new Vector2(0.25f, 0.5f), 34f, 0.2f);
            Trail("Pebbles", _look.Spark, new Color(0.75f, 0.62f, 0.4f), new Color(0.45f, 0.38f, 0.28f),
                new Vector2(0.05f, 0.11f), new Vector2(0.3f, 0.6f), 40f, 0.4f);
        }

        private void Fire()
        {
            var random = new System.Random();
            Material core = ElementArt.Tinted(_look.Solid, new Color(1f, 0.45f, 0.06f), new Color(2.8f, 0.62f, 0.03f), _made);
            Material shell = ElementArt.Tinted(_look.Solid, new Color(0.35f, 0.06f, 0.01f), new Color(1.5f, 0.2f, 0f), _made);
            Part(Keep(ElementArt.Rock(random)), core, Vector3.zero, Quaternion.identity, Vector3.one * 0.62f);
            for (int i = 0; i < 6; i++)
                Part(Keep(ElementArt.Spike(random, 4, 0.22f)), shell, Vector3.zero,
                    Quaternion.Euler(i * 60f, i * 111f, i * 37f), new Vector3(0.55f, 0.55f, 0.55f));
            _spin = new Vector3(90f, 240f, 520f);
            Trail("Flame trail", _look.Spark, new Color(1f, 0.38f, 0.03f), new Color(0.85f, 0.09f, 0.01f),
                new Vector2(0.35f, 0.85f), new Vector2(0.2f, 0.45f), 90f, 0.5f);
            Trail("Smoke", _look.Puff, new Color(0.18f, 0.10f, 0.08f, 0.35f), new Color(0.35f, 0.14f, 0.06f, 0.25f),
                new Vector2(0.4f, 0.8f), new Vector2(0.3f, 0.6f), 20f, 0.2f);
        }

        private void Ice()
        {
            var random = new System.Random();
            Material ice = ElementArt.Tinted(_look.Solid, new Color(0.55f, 0.82f, 1f), new Color(0.12f, 0.45f, 0.75f), _made);
            Material bright = ElementArt.Tinted(_look.Solid, new Color(0.9f, 0.98f, 1f), new Color(0.7f, 1.4f, 1.8f), _made);
            Quaternion forward = Quaternion.Euler(90f, 0f, 0f);
            Part(Keep(ElementArt.Spike(random, 6, 0.22f)), bright, new Vector3(0f, 0f, -0.35f), forward, new Vector3(0.9f, 1.25f, 0.9f));
            Part(Keep(ElementArt.Spike(random, 6, 0.3f)), ice, new Vector3(0f, 0f, -0.25f), Quaternion.Euler(-90f, 0f, 0f), new Vector3(0.7f, 0.5f, 0.7f));
            for (int i = 0; i < 3; i++)
            {
                Quaternion around = Quaternion.Euler(0f, 0f, i * 120f);
                Part(Keep(ElementArt.Spike(random, 5, 0.2f)), ice, around * new Vector3(0f, 0.28f, -0.2f), around * forward, new Vector3(0.5f, 0.6f, 0.5f));
            }
            _spin = new Vector3(0f, 0f, 420f);
            Trail("Frost trail", _look.Puff, new Color(0.80f, 0.93f, 1f, 0.45f), new Color(0.55f, 0.78f, 1f, 0.3f),
                new Vector2(0.35f, 0.65f), new Vector2(0.25f, 0.5f), 32f, 0.15f);
            Trail("Snow glints", _look.Spark, Color.white, new Color(0.5f, 0.88f, 1f),
                new Vector2(0.05f, 0.12f), new Vector2(0.35f, 0.7f), 55f, 0.45f);
        }

        private void Star()
        {
            Material gold = ElementArt.Tinted(_look.Solid, new Color(1f, 0.92f, 0.6f), new Color(1.5f, 1.05f, 0.28f), _made);
            Material violet = ElementArt.Tinted(_look.Solid, new Color(0.72f, 0.5f, 1f), new Color(1.4f, 0.55f, 2.8f), _made);
            Mesh star = Keep(ElementArt.Star());
            Part(star, gold, Vector3.zero, Quaternion.identity, Vector3.one);
            Part(star, violet, Vector3.zero, Quaternion.Euler(0f, 90f, 36f), Vector3.one * 0.8f);
            for (int i = 0; i < 3; i++)
                Part(star, gold, Quaternion.Euler(0f, 0f, i * 120f) * Vector3.up * 0.7f, Quaternion.identity, Vector3.one * 0.24f);
            _spin = new Vector3(0f, 200f, 380f);
            Trail("Star trail", _look.Spark, new Color(1f, 0.95f, 0.7f), new Color(0.6f, 0.75f, 1f),
                new Vector2(0.08f, 0.24f), new Vector2(0.35f, 0.8f), 70f, 0.6f);
            Trail("Violet glow", _look.Spark, new Color(0.8f, 0.45f, 1f, 0.7f), new Color(0.45f, 0.4f, 1f, 0.5f),
                new Vector2(0.3f, 0.6f), new Vector2(0.15f, 0.35f), 40f, 0.1f);
        }

        private void Trail(string name, Material material, Color a, Color b, Vector2 size, Vector2 life, float rate, float scatter)
        {
            if (material == null) return;
            if (_sparkA == default) { _sparkA = a; _sparkB = b; }
            ParticleSystem system = ElementArt.Particles(_body, name, material, a, b, size, life, new Vector2(0f, scatter), 0f, 200);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.22f;
            system.Play();
        }

        private void Update()
        {
            if (_body == null) return;
            // Spin the solid parts only, so the trails stay behind the shot.
            for (int i = 0; i < _body.childCount; i++)
            {
                Transform child = _body.GetChild(i);
                if (child.GetComponent<MeshRenderer>() == null) continue;
                Quaternion turn = Quaternion.Euler(_spin * Time.deltaTime);
                child.localPosition = turn * child.localPosition;
                child.localRotation = turn * child.localRotation;
            }
        }

        private void OnDestroy()
        {
            // A burst where the shot ends; skipped while a scene is unloading.
            if (_body != null && _look != null && gameObject.scene.isLoaded)
            {
                var burst = new GameObject("Shot burst");
                burst.transform.position = transform.position;
                ParticleSystem system = ElementArt.Particles(burst.transform, "Sparks", _look.Spark, _sparkA, _sparkB,
                    new Vector2(0.1f, 0.35f), new Vector2(0.25f, 0.6f), new Vector2(2f, 6f), 0.6f, 40);
                ParticleSystem.ShapeModule shape = system.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.2f;
                system.Play();
                system.Emit(36);
                Destroy(burst, 1f);
            }
            foreach (Object made in _made) Destroy(made);
        }
    }
}
