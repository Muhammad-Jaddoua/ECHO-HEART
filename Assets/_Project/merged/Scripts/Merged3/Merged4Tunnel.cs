using System.Collections.Generic;
using Echoheart.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Echoheart.World
{
    /// <summary>
    /// The way out of the island: a black and gold tunnel built far from the map. Stepping into the open portal dips the
    /// screen to black for a moment, places the player at the tunnel's mouth (facing the same way, so the camera does
    /// not swing), and lets them walk into it. Deep inside, the screen fades to black and the ending is shown.
    /// Nothing of it can be seen from the island, because it is far away rather than hidden behind the disc.
    /// </summary>
    public sealed class Merged4Tunnel : MonoBehaviour, IResettable
    {
        private enum Stage { Idle, Dip, Walking, Fade, Done }

        [SerializeField] private Merged3World _world;
        [SerializeField] private SessionFlowV13 _flow;
        [SerializeField] private Material _wall;
        [SerializeField] private Material _glow;

        private const float Radius = 4.4f, Length = 150f, RibSpacing = 7f;
        private const int Sides = 28;
        private const float DipSeconds = 0.35f, ClearSeconds = 0.6f, FadeSeconds = 1.6f, Depth = 34f, GiveUpSeconds = 24f;

        private readonly List<Object> _made = new List<Object>();
        private Image _cover;
        private Light _light;
        private Stage _stage;
        private float _age;

        /// <summary>True from the moment the player is inside the tunnel, so the island HUD hints can stay quiet.</summary>
        public static bool Inside { get; private set; }

        private void Awake()
        {
            Build();
            var canvasObject = new GameObject("Tunnel fade", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var image = new GameObject("Black", typeof(RectTransform), typeof(Image));
            image.transform.SetParent(canvasObject.transform, false);
            _cover = image.GetComponent<Image>();
            _cover.color = Color.clear;
            _cover.raycastTarget = false;
            var rect = (RectTransform)image.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _light = new GameObject("Tunnel light").AddComponent<Light>();
            _light.transform.SetParent(transform, false);
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.7f, 0.3f);
            _light.range = 14f;
            _light.intensity = 1.4f;
            _light.shadows = LightShadows.None;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Inside = false;

        private void OnDestroy()
        {
            Inside = false;
            foreach (Object made in _made) if (made != null) Destroy(made);
        }

        /// <summary>Starts the walk in. Safe to call every frame while the player stands in the portal.</summary>
        public void Begin()
        {
            if (_stage != Stage.Idle) return;
            _stage = Stage.Dip;
            _age = 0f;
        }

        public void ResetFor(RetryScope scope)
        {
            _stage = Stage.Idle;
            _age = 0f;
            Inside = false;
            _cover.color = Color.clear;
        }

        private void Update()
        {
            if (_stage == Stage.Idle || _stage == Stage.Done || _flow == null || _flow.State != GameState.Playing) return;
            _age += Time.deltaTime;
            switch (_stage)
            {
                case Stage.Dip:
                    Cover(Mathf.Clamp01(_age / DipSeconds));
                    if (_age >= DipSeconds) Enter();
                    break;
                case Stage.Walking:
                    Cover(1f - Mathf.Clamp01(_age / ClearSeconds));
                    Transform player = _flow.Player.Player;
                    _light.transform.position = player.position + Vector3.up * 2.4f;
                    if (player.position.z - transform.position.z >= Depth || _age >= GiveUpSeconds) { _stage = Stage.Fade; _age = 0f; }
                    break;
                case Stage.Fade:
                    Cover(Mathf.Clamp01(_age / FadeSeconds));
                    _light.transform.position = _flow.Player.Player.position + Vector3.up * 2.4f;
                    if (_age >= FadeSeconds) Finish();
                    break;
            }
        }

        private void Cover(float alpha) => _cover.color = new Color(0f, 0f, 0f, alpha);

        private void Enter()
        {
            // Same heading as the walk through the disc (north), so the camera keeps looking down the tunnel.
            _flow.Player.Teleport(transform.position + new Vector3(0f, 0.15f, 3f), Quaternion.identity);
            _stage = Stage.Walking;
            _age = 0f;
            Inside = true;
        }

        private void Finish()
        {
            _stage = Stage.Done;
            _world.EnterPortal();
            _cover.color = Color.clear; // the ending card appears over a clear screen
        }

        // ---------------- geometry ----------------

        private Vector3 Wall(float angle, float z, float inset) =>
            new Vector3(Mathf.Cos(angle) * (Radius - inset), Radius + Mathf.Sin(angle) * (Radius - inset), z);

        private void Build()
        {
            var tube = new List<Vector3>();
            var tubeTriangles = new List<int>();
            int steps = Mathf.RoundToInt(Length / 4f);
            for (int i = 0; i <= steps; i++)
                for (int j = 0; j < Sides; j++)
                    tube.Add(Wall(j / (float)Sides * Mathf.PI * 2f, i * 4f, 0f));
            for (int i = 0; i < steps; i++)
                for (int j = 0; j < Sides; j++)
                {
                    int a = i * Sides + j, b = i * Sides + (j + 1) % Sides, c = (i + 1) * Sides + j, d = (i + 1) * Sides + (j + 1) % Sides;
                    // Facing inwards: the player is inside the tube.
                    tubeTriangles.AddRange(new[] { a, c, b, b, c, d });
                }
            var tubeMesh = Keep(MakeMesh("Tunnel wall", tube, tubeTriangles));
            var wall = Part("Tunnel wall", tubeMesh, _wall, Layers.Environment);
            wall.AddComponent<MeshCollider>().sharedMesh = tubeMesh;

            var gold = new List<Vector3>();
            var goldTriangles = new List<int>();
            for (float z = 6f; z < Length; z += RibSpacing) Ring(gold, goldTriangles, z);
            for (int arm = 0; arm < 3; arm++) Helix(gold, goldTriangles, arm / 3f * Mathf.PI * 2f);
            Part("Tunnel gold", Keep(MakeMesh("Tunnel gold", gold, goldTriangles)), _glow, 0);

            var back = new GameObject("Tunnel back") { layer = Layers.Environment };
            back.transform.SetParent(transform, false);
            var box = back.AddComponent<BoxCollider>();
            box.size = new Vector3(10f, 10f, 1f);
            box.center = new Vector3(0f, 4f, -0.5f);
        }

        // A thin band round the tunnel, drawn both ways round so it never disappears.
        private void Ring(List<Vector3> vertices, List<int> triangles, float z)
        {
            for (int j = 0; j < Sides; j++)
            {
                float a0 = j / (float)Sides * Mathf.PI * 2f, a1 = (j + 1) / (float)Sides * Mathf.PI * 2f;
                Quad(vertices, triangles, Wall(a0, z - 0.22f, 0.06f), Wall(a0, z + 0.22f, 0.06f), Wall(a1, z - 0.22f, 0.06f), Wall(a1, z + 0.22f, 0.06f));
            }
        }

        // A ribbon spiralling down the wall, so the tunnel seems to turn as you walk.
        private void Helix(List<Vector3> vertices, List<int> triangles, float start)
        {
            const float turn = 0.06f, half = 0.065f;
            for (float z = 0f; z < Length - 1f; z += 1f)
            {
                float a0 = start + z * turn, a1 = start + (z + 1f) * turn;
                Quad(vertices, triangles, Wall(a0, z, 0.05f), Wall(a1, z + 1f, 0.05f), Wall(a0 + half, z, 0.05f), Wall(a1 + half, z + 1f, 0.05f));
            }
        }

        private static void Quad(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int at = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            triangles.AddRange(new[] { at, at + 2, at + 1, at + 1, at + 2, at + 3, at, at + 1, at + 2, at + 1, at + 3, at + 2 });
        }

        private static Mesh MakeMesh(string name, List<Vector3> vertices, List<int> triangles)
        {
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > 60000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private Mesh Keep(Mesh mesh) { _made.Add(mesh); return mesh; }

        private GameObject Part(string name, Mesh mesh, Material material, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }
    }
}
