using System.Collections.Generic;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// Answers "how high is the water here?" from the water mesh itself, so rivers on a slope work too.
    /// Uses no collider: a collider on the water would block the player and enemy navigation.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public sealed class Merged4Water : MonoBehaviour
    {
        private const float Cell = 4f;
        private readonly Dictionary<Vector2Int, List<int>> _cells = new Dictionary<Vector2Int, List<int>>();
        private Vector3[] _points;
        private int[] _triangles;

        private void Awake()
        {
            Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
            _points = mesh.vertices;
            for (int i = 0; i < _points.Length; i++) _points[i] = transform.TransformPoint(_points[i]);
            _triangles = mesh.triangles;
            for (int t = 0; t < _triangles.Length; t += 3)
            {
                Vector3 a = _points[_triangles[t]], b = _points[_triangles[t + 1]], c = _points[_triangles[t + 2]];
                Vector2Int low = Key(Mathf.Min(a.x, Mathf.Min(b.x, c.x)), Mathf.Min(a.z, Mathf.Min(b.z, c.z)));
                Vector2Int high = Key(Mathf.Max(a.x, Mathf.Max(b.x, c.x)), Mathf.Max(a.z, Mathf.Max(b.z, c.z)));
                for (int x = low.x; x <= high.x; x++)
                    for (int z = low.y; z <= high.y; z++)
                    {
                        var key = new Vector2Int(x, z);
                        if (!_cells.TryGetValue(key, out List<int> list)) _cells[key] = list = new List<int>();
                        list.Add(t);
                    }
            }
        }

        /// <summary>Height of the water surface above or below this point, if there is water there at all.</summary>
        public bool TrySurface(float x, float z, out float height)
        {
            height = float.MinValue;
            if (!_cells.TryGetValue(Key(x, z), out List<int> list)) return false;
            foreach (int t in list)
            {
                Vector3 a = _points[_triangles[t]], b = _points[_triangles[t + 1]], c = _points[_triangles[t + 2]];
                float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(d) < 1e-5f) continue;
                float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
                float v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
                if (u < -0.001f || v < -0.001f || u + v > 1.001f) continue;
                height = Mathf.Max(height, u * a.y + v * b.y + (1f - u - v) * c.y);
            }
            return height > float.MinValue;
        }

        private static Vector2Int Key(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));
    }
}
