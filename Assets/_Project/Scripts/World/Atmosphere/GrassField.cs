using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoheart.World
{
    /// <summary>
    /// Grows thick grass and patches of small flowers over every surface using one of the listed ground materials,
    /// keeping paths and water clear. Nothing is saved in the scene, so a new map gets grass automatically.
    /// </summary>
    public sealed class GrassField : MonoBehaviour
    {
        private const float ChunkSize = 12f;
        private const float ExcludeCell = 4f;

        /// <summary>A scene may keep grass off parts of the map (set before Start). Null grows everywhere.</summary>
        public static System.Func<Vector3, bool> Bare;

        [SerializeField] private Material _material;
        [Header("Ground material names that grow grass / that must stay clear")]
        [SerializeField] private string[] _grassy = { "Meadow", "MeadowLight", "Pine", "Amber" };
        [SerializeField] private string[] _clear = { "Path", "Sand", "ValleyWater", "Wood", "WoodLight", "Stone" };
        [Header("Amount")]
        [SerializeField, Range(0f, 12f)] private float _clumpsPerSquareMetre = 3.2f;
        [SerializeField, Range(0f, 1f)] private float _flowerShare = 0.06f;
        [SerializeField, Min(10f)] private float _range = 55f;
        [SerializeField] private Color[] _flowerColors =
        {
            new Color(1f, 0.96f, 0.86f), new Color(1f, 0.78f, 0.22f), new Color(0.62f, 0.50f, 1f)
        };

        private sealed class Patch
        {
            public Bounds Bounds;
            public Matrix4x4[] Matrices;
            public MaterialPropertyBlock Block;
            public bool Flower;
        }

        private readonly List<Patch> _patches = new List<Patch>();
        private readonly Dictionary<Vector2Int, List<(Vector3 a, Vector3 b, Vector3 c)>> _blocked =
            new Dictionary<Vector2Int, List<(Vector3, Vector3, Vector3)>>();
        private readonly Plane[] _planes = new Plane[6];
        private Mesh _clump, _flower;

        public int ClumpCount { get; private set; }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += Draw;
        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= Draw;

        private void Start()
        {
            if (_material == null) return;
            Shader.SetGlobalFloat("_EchoGrassRange", _range);
            _clump = Clump();
            _flower = Flower();

            var grounds = new List<(Mesh mesh, int sub, Matrix4x4 matrix, Color color)>();
            foreach (MeshRenderer renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
                Material[] materials = renderer.sharedMaterials;
                for (int sub = 0; sub < materials.Length && sub < filter.sharedMesh.subMeshCount; sub++)
                {
                    if (materials[sub] == null) continue;
                    string name = materials[sub].name.Replace(" (painted)", "");
                    if (System.Array.IndexOf(_clear, name) >= 0) Block(filter.sharedMesh, sub, renderer.localToWorldMatrix);
                    else if (System.Array.IndexOf(_grassy, name) >= 0)
                        grounds.Add((filter.sharedMesh, sub, renderer.localToWorldMatrix, materials[sub].GetColor("_BaseColor")));
                }
            }
            Grow(grounds);
            _blocked.Clear();
        }

        private void Block(Mesh mesh, int sub, Matrix4x4 matrix)
        {
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.GetTriangles(sub);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = matrix.MultiplyPoint3x4(vertices[triangles[i]]);
                Vector3 b = matrix.MultiplyPoint3x4(vertices[triangles[i + 1]]);
                Vector3 c = matrix.MultiplyPoint3x4(vertices[triangles[i + 2]]);
                int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) / ExcludeCell), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / ExcludeCell);
                int z0 = Mathf.FloorToInt(Mathf.Min(a.z, b.z, c.z) / ExcludeCell), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / ExcludeCell);
                for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    var key = new Vector2Int(x, z);
                    if (!_blocked.TryGetValue(key, out var list)) _blocked[key] = list = new List<(Vector3, Vector3, Vector3)>();
                    list.Add((a, b, c));
                }
            }
        }

        // True when a path, plank or water surface lies over this point.
        private bool Covered(Vector3 p)
        {
            var key = new Vector2Int(Mathf.FloorToInt(p.x / ExcludeCell), Mathf.FloorToInt(p.z / ExcludeCell));
            if (!_blocked.TryGetValue(key, out var list)) return false;
            foreach ((Vector3 a, Vector3 b, Vector3 c) in list)
            {
                float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(d) < 1e-5f) continue;
                float u = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d;
                float v = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d;
                if (u < -0.03f || v < -0.03f || u + v > 1.03f) continue;
                float height = u * a.y + v * b.y + (1f - u - v) * c.y;
                if (height > p.y - 0.4f && height < p.y + 2.5f) return true;
            }
            return false;
        }

        private void Grow(List<(Mesh mesh, int sub, Matrix4x4 matrix, Color color)> grounds)
        {
            var random = new System.Random(402);
            float Next() => (float)random.NextDouble();
            var buckets = new Dictionary<(Vector2Int chunk, Color color, bool flower), List<Matrix4x4>>();

            foreach (var ground in grounds)
            {
                Vector3[] vertices = ground.mesh.vertices;
                int[] triangles = ground.mesh.GetTriangles(ground.sub);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = ground.matrix.MultiplyPoint3x4(vertices[triangles[i]]);
                    Vector3 b = ground.matrix.MultiplyPoint3x4(vertices[triangles[i + 1]]);
                    Vector3 c = ground.matrix.MultiplyPoint3x4(vertices[triangles[i + 2]]);
                    Vector3 cross = Vector3.Cross(b - a, c - a);
                    float area = cross.magnitude * 0.5f;
                    if (area < 1e-4f || cross.normalized.y < 0.72f) continue;
                    float wanted = area * _clumpsPerSquareMetre;
                    int count = (int)wanted + (Next() < wanted - (int)wanted ? 1 : 0);
                    for (int n = 0; n < count; n++)
                    {
                        float r1 = Mathf.Sqrt(Next()), r2 = Next();
                        Vector3 p = a * (1f - r1) + b * (r1 * (1f - r2)) + c * (r1 * r2);
                        if (Covered(p) || (Bare != null && Bare(p))) continue;
                        // Taller drifts and short clearings, so it reads as meadow rather than carpet.
                        float drift = Mathf.PerlinNoise(p.x * 0.11f + 31f, p.z * 0.11f + 17f);
                        bool flower = Next() < _flowerShare && Mathf.PerlinNoise(p.x * 0.07f + 5f, p.z * 0.07f + 9f) > 0.55f;
                        Color color = flower && _flowerColors.Length > 0
                            ? _flowerColors[Mathf.Abs(Mathf.FloorToInt(Mathf.PerlinNoise(p.x * 0.05f, p.z * 0.05f) * 11f)) % _flowerColors.Length]
                            : ground.color;
                        var chunk = new Vector2Int(Mathf.FloorToInt(p.x / ChunkSize), Mathf.FloorToInt(p.z / ChunkSize));
                        var key = (chunk, color, flower);
                        if (!buckets.TryGetValue(key, out List<Matrix4x4> list)) buckets[key] = list = new List<Matrix4x4>();
                        float scale = Mathf.Lerp(0.6f, 1.5f, drift) * Mathf.Lerp(0.8f, 1.2f, Next());
                        list.Add(Matrix4x4.TRS(p, Quaternion.Euler(0f, Next() * 360f, 0f), new Vector3(1f, scale, 1f)));
                    }
                }
            }

            foreach (var pair in buckets)
            {
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", pair.Key.color);
                block.SetFloat("_Flower", pair.Key.flower ? 1f : 0f);
                for (int start = 0; start < pair.Value.Count; start += 500)
                {
                    Matrix4x4[] matrices = pair.Value.GetRange(start, Mathf.Min(500, pair.Value.Count - start)).ToArray();
                    var bounds = new Bounds(matrices[0].GetColumn(3), Vector3.zero);
                    foreach (Matrix4x4 m in matrices) bounds.Encapsulate((Vector3)m.GetColumn(3));
                    bounds.Expand(new Vector3(1.5f, 2.5f, 1.5f));
                    _patches.Add(new Patch { Bounds = bounds, Matrices = matrices, Block = block, Flower = pair.Key.flower });
                    ClumpCount += matrices.Length;
                }
            }
        }

        private void Draw(ScriptableRenderContext context, Camera view)
        {
            if (view.cameraType == CameraType.Preview || view.cameraType == CameraType.Reflection || _material == null) return;
            GeometryUtility.CalculateFrustumPlanes(view, _planes);
            Vector3 eye = view.transform.position;
            float limit = _range * _range;
            foreach (Patch patch in _patches)
            {
                if (patch.Bounds.SqrDistance(eye) > limit || !GeometryUtility.TestPlanesAABB(_planes, patch.Bounds)) continue;
                var parameters = new RenderParams(_material)
                {
                    camera = view,
                    worldBounds = patch.Bounds,
                    matProps = patch.Block,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = true
                };
                Graphics.RenderMeshInstanced(parameters, patch.Flower ? _flower : _clump, 0, patch.Matrices);
            }
        }

        // Seven curved blades fanning out from one spot. uv.y is the height fraction the shader bends by.
        private static Mesh Clump()
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int blade = 0; blade < 7; blade++)
            {
                float turn = blade * 2.39996f;
                var out_ = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                var side = new Vector3(-out_.z, 0f, out_.x);
                Vector3 root = out_ * (0.04f + 0.035f * (blade % 3));
                float height = 0.24f + 0.07f * ((blade * 3) % 4);
                float lean = 0.05f + 0.04f * (blade % 3);
                int first = vertices.Count;
                vertices.Add(root - side * 0.032f);
                vertices.Add(root + side * 0.032f);
                vertices.Add(root + out_ * (lean * 0.35f) + Vector3.up * (height * 0.6f) - side * 0.022f);
                vertices.Add(root + out_ * (lean * 0.35f) + Vector3.up * (height * 0.6f) + side * 0.022f);
                vertices.Add(root + out_ * lean + Vector3.up * height);
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0f, 0.6f)); uvs.Add(new Vector2(1f, 0.6f));
                uvs.Add(new Vector2(0.5f, 1f));
                triangles.AddRange(new[] { first, first + 2, first + 1, first + 1, first + 2, first + 3, first + 2, first + 4, first + 3 });
            }
            return Build("GrassClump", vertices, uvs, triangles);
        }

        // A thin stem with a six-petal head. uv.x above 1 marks petals so the shader colours them.
        private static Mesh Flower()
        {
            var vertices = new List<Vector3>
            {
                new Vector3(-0.008f, 0f, 0f), new Vector3(0.008f, 0f, 0f), new Vector3(0f, 0.34f, 0f)
            };
            var uvs = new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.9f) };
            var triangles = new List<int> { 0, 2, 1 };
            int centre = vertices.Count;
            vertices.Add(new Vector3(0f, 0.355f, 0f));
            uvs.Add(new Vector2(3f, 1f));
            for (int i = 0; i < 12; i++)
            {
                float angle = i / 12f * Mathf.PI * 2f;
                float radius = i % 2 == 0 ? 0.075f : 0.032f;
                vertices.Add(new Vector3(Mathf.Cos(angle) * radius, 0.34f + radius * 0.2f, Mathf.Sin(angle) * radius));
                uvs.Add(new Vector2(2f, 1f));
            }
            for (int i = 0; i < 12; i++) triangles.AddRange(new[] { centre, centre + 1 + (i + 1) % 12, centre + 1 + i });
            return Build("GrassFlower", vertices, uvs, triangles);
        }

        private static Mesh Build(string name, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            if (_clump != null) Destroy(_clump);
            if (_flower != null) Destroy(_flower);
        }
    }
}
