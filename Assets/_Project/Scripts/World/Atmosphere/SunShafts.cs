using System.Collections.Generic;
using Echoheart.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoheart.World
{
    /// <summary>
    /// Light shafts standing in the world around the player, leaning toward the sun. They are tied to world cells,
    /// so walking moves you past them instead of dragging them along.
    /// </summary>
    public sealed class SunShafts : MonoBehaviour
    {
        [SerializeField] private Material _material;
        [SerializeField, Min(3f)] private float _cellSize = 8f;
        [SerializeField, Min(1)] private int _cellsAround = 5;
        [SerializeField, Range(0f, 1f)] private float _density = 0.4f;
        [SerializeField] private Vector2 _width = new Vector2(0.7f, 2.6f);
        [SerializeField] private Vector2 _length = new Vector2(14f, 24f);
        [SerializeField, Range(0f, 2f)] private float _brightness = 0.55f;

        private sealed class Shaft
        {
            public MeshRenderer Renderer;
            public Vector3 Foot;
            public float Width, Length, Seed;
        }

        private readonly Dictionary<Vector2Int, Shaft> _live = new Dictionary<Vector2Int, Shaft>();
        private readonly Stack<Shaft> _spare = new Stack<Shaft>();
        private readonly List<Vector2Int> _gone = new List<Vector2Int>();
        private MaterialPropertyBlock _block;
        private Mesh _quad;

        public void Set(Vector3 focus, Camera view, Vector3 towardSun, Color color, float strength)
        {
            if (_material == null || view == null) return;
            _block ??= new MaterialPropertyBlock();
            var centre = new Vector2Int(Mathf.RoundToInt(focus.x / _cellSize), Mathf.RoundToInt(focus.z / _cellSize));
            Release(centre, strength <= 0.01f);
            if (strength <= 0.01f) return;

            for (int x = -_cellsAround; x <= _cellsAround; x++)
            for (int z = -_cellsAround; z <= _cellsAround; z++)
            {
                var cell = new Vector2Int(centre.x + x, centre.y + z);
                if (_live.ContainsKey(cell) || Hash(cell, 0) > _density) continue;
                Shaft shaft = _spare.Count > 0 ? _spare.Pop() : Create();
                var at = new Vector3((cell.x + Hash(cell, 1) - 0.5f) * _cellSize, focus.y + 40f, (cell.y + Hash(cell, 2) - 0.5f) * _cellSize);
                shaft.Foot = Physics.Raycast(at, Vector3.down, out RaycastHit ground, 90f, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore)
                    ? ground.point : new Vector3(at.x, focus.y - 1f, at.z);
                shaft.Width = Mathf.Lerp(_width.x, _width.y, Hash(cell, 3));
                shaft.Length = Mathf.Lerp(_length.x, _length.y, Hash(cell, 4));
                shaft.Seed = Hash(cell, 5) * 40f;
                shaft.Renderer.enabled = true;
                _live[cell] = shaft;
            }

            Vector3 eye = view.transform.position;
            float reach = _cellSize * _cellsAround;
            // Strongest when looking toward the sun.
            float facing = Mathf.Lerp(0.55f, 1.15f, Mathf.InverseLerp(-0.5f, 0.8f, Vector3.Dot(view.transform.forward, towardSun)));
            foreach (Shaft shaft in _live.Values)
            {
                Vector3 toEye = eye - (shaft.Foot + towardSun * (shaft.Length * 0.35f));
                Vector3 side = Vector3.Cross(towardSun, toEye).normalized;
                Transform t = shaft.Renderer.transform;
                t.SetPositionAndRotation(shaft.Foot + towardSun * (shaft.Length * 0.5f),
                    Quaternion.LookRotation(Vector3.Cross(side, towardSun), towardSun));
                t.localScale = new Vector3(shaft.Width, shaft.Length, 1f);

                float distance = new Vector2(toEye.x, toEye.z).magnitude;
                float fade = Mathf.SmoothStep(0f, 1f, (distance - 3f) / 7f) * Mathf.SmoothStep(0f, 1f, (reach - distance) / 12f);
                float breathe = 0.75f + 0.25f * Mathf.Sin(Time.time * 0.35f + shaft.Seed);
                Color tint = color;
                tint.a = strength * _brightness * fade * breathe * facing;
                _block.SetColor("_Color", tint);
                _block.SetFloat("_Seed", shaft.Seed);
                shaft.Renderer.SetPropertyBlock(_block);
            }
        }

        private void Release(Vector2Int centre, bool all)
        {
            _gone.Clear();
            foreach (Vector2Int cell in _live.Keys)
                if (all || Mathf.Abs(cell.x - centre.x) > _cellsAround || Mathf.Abs(cell.y - centre.y) > _cellsAround)
                    _gone.Add(cell);
            foreach (Vector2Int cell in _gone)
            {
                _live[cell].Renderer.enabled = false;
                _spare.Push(_live[cell]);
                _live.Remove(cell);
            }
        }

        private Shaft Create()
        {
            if (_quad == null)
            {
                _quad = new Mesh { name = "SunShaft" };
                _quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
                _quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
                _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            }
            var go = new GameObject("Sun shaft");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return new Shaft { Renderer = renderer };
        }

        private static float Hash(Vector2Int cell, int salt)
        {
            float value = Mathf.Sin(cell.x * 127.1f + cell.y * 311.7f + salt * 74.7f) * 43758.5453f;
            return value - Mathf.Floor(value);
        }

        private void OnDestroy()
        {
            if (_quad != null) Destroy(_quad);
        }
    }
}
