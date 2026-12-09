using System.Collections.Generic;
using Echoheart.Audio;
using Echoheart.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Echoheart.World
{
    /// <summary>
    /// The gate on the lake island: a stone disc in a rim with the Island Heart carved into it, one cavity per
    /// chamber. The player sets collected echoes into it one press at a time. With all four seated the carving glows,
    /// the disc sinks back into the rim, brightens until it can hardly be seen and becomes a portal; walking through
    /// the portal ends the run. Local space: x is the viewer's right, y up, z points away from the viewer.
    ///
    ///   Closed --(fourth echo seated)--> Waking -> Sinking -> Blinding -> Open --(walk through, once)--> done
    ///   any state --(new game)--> Closed
    /// </summary>
    public sealed class Merged4Gate : MonoBehaviour, IResettable
    {
        private enum Stage { Closed, Waking, Sinking, Blinding, Open }

        [SerializeField] private Merged3World _world;
        [SerializeField] private SessionFlowV13 _flow;
        [Tooltip("Dark weathered face. Also the base for the carving and the cavity floors.")]
        [SerializeField] private Material _stone;
        [Tooltip("Tarnished gold rim.")]
        [SerializeField] private Material _gold;
        [Tooltip("A lit material with emission, tinted at run time for the portal's edge.")]
        [SerializeField] private Material _lit;
        [SerializeField] private Material _portal;
        [SerializeField] private Material _flash;
        [SerializeField] private Material _spark;
        [Tooltip("Objects of the older ending that this gate replaces.")]
        [SerializeField] private Renderer[] _hide;
        [Tooltip("When set, stepping into the open portal walks into the tunnel instead of ending the game at once.")]
        [SerializeField] private Merged4Tunnel _tunnel;
        [Header("Sounds")]
        [SerializeField] private AudioClip _placeSound;
        [SerializeField] private AudioClip _beatSound, _wakeSound, _sinkSound, _openSound, _humSound;

        private const float WaitSeconds = 1.8f, WakeSeconds = 2f, SinkSeconds = 3f, BlindSeconds = 1.3f, RevealSeconds = 1.4f;
        private const float SinkDepth = 0.62f, Front = -0.1f, Recess = 0.24f, FaceRadius = 1.93f, Unit = 0.0036f;
        private const float FlightSeconds = 1f, Reach = 5f;
        // The opening sound builds for this long before its boom, so it starts that much ahead of the portal.
        private const float OpenLead = 1.05f;
        // A soft warm lamp so the gold catches a sheen even though the gate faces away from the sun.
        private const float IdleLight = 1.9f;
        private const int UnpaintedLayer = 2; // Unity's built-in Ignore Raycast
        private static readonly Color RimRest = new Color(0.13f, 0.085f, 0.024f);

        private static readonly string[] Names = { "Stone", "Cinder", "Frost", "Aether" };
        private static readonly int[] PlaceOrder = { 0, 2, 1, 3 };
        private static readonly Color[] Element =
            { new Color(1f, 0.68f, 0.22f), new Color(1f, 0.28f, 0.04f), new Color(0.3f, 0.75f, 1f), new Color(0.66f, 0.34f, 1f) };
        // The same outline as the HUD heart, drawn on a 1000 x 1000 sheet with y downwards.
        private static readonly float[][] Chambers =
        {
            new float[] { 505,305, 430,282, 340,292, 262,338, 204,420, 172,522, 180,612, 222,672, 300,640, 400,582, 505,520, 528,425 },
            new float[] { 505,305, 600,282, 698,292, 780,322, 808,372, 858,386, 878,428, 852,458, 872,494, 760,496, 640,480, 505,520, 528,425 },
            new float[] { 505,520, 400,582, 300,640, 222,672, 262,738, 352,788, 474,832, 592,884, 694,934, 660,832, 606,714, 540,610 },
            new float[] { 505,520, 640,480, 760,496, 872,494, 902,592, 892,700, 854,802, 806,886, 756,942, 722,952, 694,934, 660,832, 606,714, 540,610 }
        };
        // Great vessels, back to front: each line is width followed by its points.
        private static readonly float[][][] Vessels =
        {
            new[] { new float[] { 96, 335,340, 306,215, 298,85 } },
            new[] { new float[] { 84, 292,640, 264,720, 250,806 } },
            new[] { new float[] { 44, 790,362, 868,344, 934,350 }, new float[] { 44, 822,420, 884,428, 936,450 } },
            new[] { new float[] { 92, 482,352, 450,240, 480,142, 590,104, 706,142, 748,236, 736,350 },
                    new float[] { 46, 512,135, 488,48 }, new float[] { 42, 590,110, 592,28 }, new float[] { 42, 662,128, 704,50 } },
            new[] { new float[] { 88, 600,372, 578,300, 596,246 }, new float[] { 62, 596,256, 696,224, 872,226 }, new float[] { 52, 596,256, 510,226, 424,240 } }
        };
        // Where each echo sits (sheet position), how large and how far turned to follow its cavity.
        private static readonly Vector4[] Seat =
        {
            new Vector4(350, 470, 0.95f, 8f), new Vector4(668, 392, 0.68f, -6f),
            new Vector4(450, 730, 0.82f, 42f), new Vector4(722, 672, 1.02f, 14f)
        };

        private readonly bool[] _placed = new bool[4];
        private readonly Merged4Echo[] _echoes = new Merged4Echo[4];
        private readonly Material[] _floor = new Material[4];
        private readonly List<Object> _made = new List<Object>();
        private readonly MaterialPropertyBlock[] _blocks = new MaterialPropertyBlock[1];
        private Material _carving, _rim;
        private Transform _disc, _portalRoot;
        private MeshRenderer _flashDisc;
        private ParticleSystem _motes;
        private readonly Transform[] _swirls = new Transform[3];
        private Collider _block;
        private Light _light;
        private WorldAudioV15 _audio;
        private AudioSource _voice, _heart, _hum;
        private readonly bool[] _bumping = new bool[4];
        private Stage _stage;
        private float _age;
        private int _flying = -1;
        private float _flight;
        private Vector3 _from;
        private string _prompt = string.Empty;

        public bool Open => _stage == Stage.Open;
        public bool IsPlaced(int echo) => _placed[echo];
        public int PlacedCount { get { int n = 0; foreach (bool p in _placed) if (p) n++; return n; } }

        private void Start()
        {
            if (_world == null || _flow == null || _stone == null || _gold == null || _lit == null || _portal == null || _flash == null)
            {
                Debug.LogError("Merged4Gate needs the world, the flow and its materials.", this);
                enabled = false;
                return;
            }
            _audio = FindFirstObjectByType<WorldAudioV15>();
            // The gate is now the only ending: retire the floating heart and its "restore" prompt.
            var oldHeart = FindFirstObjectByType<IslandHeartV13>();
            if (oldHeart != null) oldHeart.enabled = false;
            if (_hide != null) foreach (var renderer in _hide) if (renderer != null) renderer.enabled = false;
            Build();
            _voice = Source("Gate voice", 0f, false);
            _heart = Source("Gate heartbeat", 1f, false);
            _hum = Source("Portal hum", 1f, true);
            _world.SetPlacedSource(IsPlaced);
            _world.SetGate(() => Open);
        }

        // ---------------- play ----------------

        private void Update()
        {
            if (_flow.State != GameState.Playing) { Say(string.Empty); _voice.Pause(); _hum.Pause(); return; }
            _voice.UnPause();
            Hum();
            Transform player = _flow.Player.Player;
            if (player == null) return;
            if (_flying >= 0) Fly(player);
            if (_stage != Stage.Closed) Advance();
            Beat();
            if (_stage == Stage.Closed) Offer(player);
            else if (_stage == Stage.Open) Enter(player);
            else Say(string.Empty);
        }

        private void Offer(Transform player)
        {
            Vector3 local = transform.InverseTransformPoint(player.position + Vector3.up);
            bool near = new Vector2(local.x, local.z).magnitude < Reach && Mathf.Abs(local.y) < 4f;
            if (!near || _flying >= 0 || PlacedCount == 4) { Say(string.Empty); return; }
            int next = -1;
            foreach (int echo in PlaceOrder)
                if (_world.Defeated(echo) && !_placed[echo]) { next = echo; break; }
            if (next < 0) { Say("The heart waits for its echoes  ·  " + PlacedCount + " / 4 placed"); return; }
            if (local.z > 0.4f) { Say("Step round to the face of the gate"); return; }
            Say("E  Place the " + Names[next] + " Echo");
            bool pressed = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
            if (pressed) Place(next);
        }

        /// <summary>Sends a collected echo from the player into its cavity.</summary>
        public bool Place(int echo)
        {
            if (_stage != Stage.Closed || _flying >= 0 || _placed[echo] || !_world.Defeated(echo)) return false;
            _from = _flow.Player.Player.position + Vector3.up * 1.1f;
            _echoes[echo] = Merged4Echo.Build(echo, _from, true, _disc);
            if (_echoes[echo] == null) return false;
            _flying = echo;
            _flight = 0f;
            Say(string.Empty);
            if (_audio != null) _audio.PlayWorld(WorldCueV15.Power, _from);
            return true;
        }

        private void Fly(Transform player)
        {
            _flight += Time.deltaTime / FlightSeconds;
            Merged4Echo echo = _echoes[_flying];
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_flight));
            Vector3 to = _disc.TransformPoint(SeatPosition(_flying));
            echo.transform.position = Vector3.Lerp(_from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.1f);
            echo.transform.rotation = Quaternion.Slerp(echo.transform.rotation, transform.rotation * Quaternion.Euler(0f, 0f, Seat[_flying].w), k);
            echo.transform.localScale = Vector3.Lerp(Vector3.one * 0.35f, SeatScale(_flying), k);
            if (_flight < 1f) return;
            Settle(_flying);
            _flying = -1;
        }

        private void Settle(int echo)
        {
            Merged4Echo model = _echoes[echo];
            model.transform.localPosition = SeatPosition(echo);
            model.transform.localRotation = Quaternion.Euler(0f, 0f, Seat[echo].w);
            model.transform.localScale = SeatScale(echo);
            model.Rest();
            _placed[echo] = true;
            Play(_voice, _placeSound, 0.9f);
            if (PlacedCount < 4) return;
            _stage = Stage.Waking;
            _age = -WaitSeconds;
        }

        // Chambers that hold their echo bump in the order the blood travels, in step with the HUD.
        private void Beat()
        {
            float surge = _stage == Stage.Closed ? 0f : Mathf.Clamp01(_age / (WakeSeconds + SinkSeconds));
            for (int i = 0; i < 4; i++)
            {
                if (!_placed[i]) { Emit(_floor[i], Color.black); continue; }
                float bump = Merged4Beat.Pulse(i, Time.unscaledTime);
                bool thumping = bump > 0.05f;
                if (thumping && !_bumping[i] && _stage < Stage.Blinding) Play(_heart, _beatSound, 0.8f);
                _bumping[i] = thumping;
                if (_echoes[i] != null) _echoes[i].transform.localScale = SeatScale(i) * (1f + bump * 0.16f);
                Emit(_floor[i], Element[i] * (0.35f + bump * 1.9f + surge * surge * 7f));
            }
        }

        private void Advance()
        {
            if (_stage == Stage.Open)
            {
                _age += Time.deltaTime;
                float fade = 1f - Mathf.Clamp01(_age / RevealSeconds);
                Flash(fade);
                for (int i = 0; i < _swirls.Length; i++) _swirls[i].Rotate(0f, 0f, Time.deltaTime * (9f + i * 7f), Space.Self);
                _light.intensity = Mathf.Lerp(IdleLight, 14f, fade);
                return;
            }
            float before = _age;
            _age += Time.deltaTime;
            if (_age < 0f) return;
            if (before < 0f) Play(_voice, _wakeSound, 0.8f);
            if (before < WakeSeconds && _age >= WakeSeconds) Play(_voice, _sinkSound, 0.9f);
            float opening = WakeSeconds + SinkSeconds + BlindSeconds - OpenLead;
            if (before < opening && _age >= opening) Play(_voice, _openSound, 1f);
            float wake = Mathf.Clamp01(_age / WakeSeconds);
            float sink = Mathf.Clamp01((_age - WakeSeconds) / SinkSeconds);
            float blind = Mathf.Clamp01((_age - WakeSeconds - SinkSeconds) / BlindSeconds);
            _stage = sink <= 0f ? Stage.Waking : blind <= 0f ? Stage.Sinking : Stage.Blinding;

            Emit(_carving, new Color(1f, 0.72f, 0.3f) * (wake * 0.8f + sink * 3f + blind * 8f));
            _disc.localPosition = new Vector3(Mathf.Sin(Time.time * 47f) * 0.008f * sink, 0f, Mathf.SmoothStep(0f, 1f, sink) * SinkDepth);
            _light.color = new Color(1f, 0.76f, 0.38f);
            _light.intensity = IdleLight + wake * 3f + sink * 6f + blind * 8f;
            Emit(_rim, RimRest + new Color(1f, 0.7f, 0.26f) * (wake * 0.18f + sink * 0.8f + blind * 4f));
            Flash(Mathf.Max(sink * sink * 0.45f, blind));
            if (blind >= 1f) Reveal();
        }

        private void Reveal()
        {
            _stage = Stage.Open;
            _age = 0f;
            _disc.gameObject.SetActive(false);
            _portalRoot.gameObject.SetActive(true);
            _motes.Play();
            _block.enabled = false;
            _light.color = new Color(1f, 0.64f, 0.16f);
            Emit(_rim, RimRest);
            Emit(_carving, new Color(0.1f, 0.062f, 0.014f)); // the band between the gold beads shares this
            _world.GateOpened();
        }

        private void Enter(Transform player)
        {
            Say(string.Empty);
            Vector3 local = transform.InverseTransformPoint(player.position + Vector3.up * 0.9f);
            if (Mathf.Abs(local.z) < 0.55f && Mathf.Abs(local.x) < 1.7f && local.y > -2.8f && local.y < 1.9f)
            {
                if (_tunnel != null) _tunnel.Begin();
                else _world.EnterPortal();
            }
        }

        public void ResetFor(RetryScope scope)
        {
            if (_disc == null) return;
            Say(string.Empty);
            if (scope != RetryScope.NewGame)
            {
                if (_flying >= 0) { Settle(_flying); _flying = -1; }
                return;
            }
            _flying = -1;
            _voice.Stop();
            _hum.Stop();
            for (int i = 0; i < 4; i++)
            {
                _placed[i] = false;
                if (_echoes[i] != null) Destroy(_echoes[i].gameObject);
                _echoes[i] = null;
                Emit(_floor[i], Color.black);
            }
            _stage = Stage.Closed;
            _age = 0f;
            Emit(_carving, Color.black);
            Emit(_rim, RimRest);
            _disc.localPosition = Vector3.zero;
            _disc.gameObject.SetActive(true);
            _portalRoot.gameObject.SetActive(false);
            _motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _block.enabled = true;
            _light.color = new Color(1f, 0.76f, 0.38f);
            _light.intensity = IdleLight;
            Flash(0f);
        }

        private AudioSource Source(string name, float spatial, bool loop)
        {
            var source = Child(name, transform).gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = spatial;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 6f;
            source.maxDistance = 24f;
            source.dopplerLevel = 0f;
            return source;
        }

        private void Play(AudioSource source, AudioClip clip, float volume)
        {
            if (clip != null) source.PlayOneShot(clip, volume * (_audio != null ? _audio.SfxVolume : 1f));
        }

        // The portal hums while it is open, fading in with the flash and out with distance.
        private void Hum()
        {
            if (_stage != Stage.Open || _humSound == null) { if (_hum.isPlaying) _hum.Stop(); return; }
            _hum.volume = 0.55f * Mathf.Clamp01(_age / RevealSeconds) * (_audio != null ? _audio.SfxVolume : 1f);
            _hum.UnPause();
            if (_hum.isPlaying) return;
            _hum.clip = _humSound;
            _hum.Play();
        }

        private void Say(string text)
        {
            if (text == _prompt) return;
            _prompt = text;
            GameEvents.RaisePromptChanged(text);
        }

        private void Flash(float alpha)
        {
            _flashDisc.enabled = alpha > 0.003f;
            if (!_flashDisc.enabled) return;
            if (_blocks[0] == null) _blocks[0] = new MaterialPropertyBlock();
            _blocks[0].SetColor("_BaseColor", new Color(2.2f, 2f, 1.6f, alpha));
            _flashDisc.SetPropertyBlock(_blocks[0]);
        }

        private static void Emit(Material material, Color color) => material.SetColor("_EmissionColor", color);

        private static Vector2 Sheet(float u, float v) => new Vector2((u - 540f) * Unit, (500f - v) * Unit);

        private static Vector3 SeatPosition(int i)
        {
            Vector2 at = Sheet(Seat[i].x, Seat[i].y);
            return new Vector3(at.x, at.y, Front + 0.03f);
        }

        // Flattened front to back so the echo nestles into its cavity.
        private static Vector3 SeatScale(int i) => new Vector3(Seat[i].z, Seat[i].z, Seat[i].z * 0.62f);

        private void OnDestroy()
        {
            foreach (Object made in _made) if (made != null) Destroy(made);
        }

        // ---------------- building ----------------

        private void Build()
        {
            _carving = Worn(_stone, new Color(0.3f, 0.23f, 0.15f));
            _rim = Worn(_gold, Color.white);
            Emit(_rim, RimRest);
            for (int i = 0; i < 4; i++) _floor[i] = Worn(_stone, Color.Lerp(new Color(0.34f, 0.3f, 0.27f), Element[i], 0.16f));

            _disc = Child("Gate disc", transform);
            Face(_disc);
            Show(_disc, "Back", Fan(FaceRadius, 0.28f, false), _stone);

            // The frame stands still while the face sinks into it: two gold beads, a dark band and rivets between.
            Transform frame = Child("Gate frame", transform);
            Show(frame, "Inner bead", Revolve(new[] { new Vector2(1.92f, 0.3f), new Vector2(1.92f, -0.22f), new Vector2(1.97f, -0.34f),
                new Vector2(2.07f, -0.39f), new Vector2(2.17f, -0.34f), new Vector2(2.2f, -0.24f) }), _rim);
            Show(frame, "Band", Revolve(new[] { new Vector2(2.2f, -0.24f), new Vector2(2.47f, -0.26f) }), _carving);
            Show(frame, "Outer bead", Revolve(new[] { new Vector2(2.47f, -0.26f), new Vector2(2.52f, -0.38f), new Vector2(2.64f, -0.4f),
                new Vector2(2.72f, -0.32f), new Vector2(2.75f, -0.18f), new Vector2(2.75f, 0.32f), new Vector2(2.6f, 0.36f),
                new Vector2(1.92f, 0.3f) }), _rim);
            Mesh rivet = Revolve(new[] { new Vector2(0.1f, 0f), new Vector2(0.085f, -0.05f), new Vector2(0.045f, -0.085f), new Vector2(0.001f, -0.095f) });
            for (int i = 0; i < 16; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI * 2f / 16f;
                var stud = Show(frame, "Rivet", rivet, _rim).transform;
                stud.localPosition = new Vector3(Mathf.Cos(angle) * 2.335f, Mathf.Sin(angle) * 2.335f, -0.25f);
                stud.localScale = Vector3.one * (i % 4 == 0 ? 1.25f : 0.9f);
            }

            _flashDisc = Show(Child("Gate flash", transform), "Flash", Fan(2.02f, -0.43f, true), _flash);
            _flashDisc.enabled = false;

            _portalRoot = Child("Gate portal", transform);
            Show(_portalRoot, "Depth front", Fan(1.95f, 0f, true), _portal);
            Show(_portalRoot, "Depth back", Fan(1.95f, 0.02f, false), _portal);
            Material halo = Tint(new Color(0.45f, 0.31f, 0.1f));
            Emit(halo, new Color(0.62f, 0.38f, 0.07f));
            Show(_portalRoot, "Edge", Revolve(new[] { new Vector2(1.82f, 0f), new Vector2(1.85f, -0.04f), new Vector2(1.9f, -0.04f), new Vector2(1.93f, 0f) }), halo);
            // Thin gold arms turning at three depths: faint and slow far in, brighter and quicker near the surface.
            for (int i = 0; i < _swirls.Length; i++)
            {
                Material streak = Tint(new Color(0.1f, 0.07f, 0.02f));
                Emit(streak, new Color(1f, 0.62f, 0.14f) * (0.1f + i * 0.24f));
                _swirls[i] = Show(_portalRoot, "Swirl " + i, Spiral(5 - i, 1.82f - i * 0.16f, 0.35f + i * 0.28f, 0.05f - i * 0.012f), streak).transform;
                _swirls[i].localPosition = new Vector3(0f, 0f, -0.006f - i * 0.006f);
                _swirls[i].localRotation = Quaternion.Euler(0f, 0f, i * 47f);
            }
            _motes = Motes(_portalRoot);
            _portalRoot.gameObject.SetActive(false);

            var wall = Child("Gate wall", transform).gameObject;
            wall.layer = Layers.Environment;
            var box = wall.AddComponent<BoxCollider>();
            box.size = new Vector3(3.8f, 4.4f, 0.45f);
            _block = box;

            _light = Child("Gate light", transform).gameObject.AddComponent<Light>();
            _light.transform.localPosition = new Vector3(0f, 0f, -1.4f);
            _light.type = LightType.Point;
            _light.range = 14f;
            _light.color = new Color(1f, 0.76f, 0.38f);
            _light.intensity = IdleLight;
        }

        private Material Tint(Color color)
        {
            var material = new Material(_lit);
            material.SetColor("_BaseColor", color);
            material.SetColor("_EmissionColor", Color.black);
            material.EnableKeyword("_EMISSION");
            _made.Add(material);
            return material;
        }

        // A copy of a weathered material that can be tinted and made to glow without touching the asset.
        private Material Worn(Material source, Color tint)
        {
            var material = new Material(source);
            material.SetColor("_BaseColor", tint);
            material.SetTexture("_EmissionMap", null);
            material.SetColor("_EmissionColor", Color.black);
            material.EnableKeyword("_EMISSION");
            _made.Add(material);
            return material;
        }

        private static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private MeshRenderer Show(Transform parent, string name, Mesh mesh, params Material[] materials)
        {
            _made.Add(mesh);
            Transform child = Child(name, parent);
            // WorldStyle repaints lit scenery on its layers with a flat shader, which would lose the metal and the glow.
            child.gameObject.layer = UnpaintedLayer;
            child.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = child.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        // The carved face: a fine grid whose depth follows the heart, with each cavity floor as its own material.
        private void Face(Transform parent)
        {
            const int cells = 170;
            var outlines = new Vector2[4][];
            for (int i = 0; i < 4; i++) outlines[i] = Smooth(Chambers[i]);
            var vertices = new Vector3[(cells + 1) * (cells + 1)];
            var cavity = new int[vertices.Length];
            var depth = new float[vertices.Length];
            var inside = new bool[vertices.Length];
            var coords = new Vector2[vertices.Length];
            for (int y = 0; y <= cells; y++)
                for (int x = 0; x <= cells; x++)
                {
                    int at = y * (cells + 1) + x;
                    var p = new Vector2((x / (float)cells * 2f - 1f) * FaceRadius, (y / (float)cells * 2f - 1f) * FaceRadius);
                    inside[at] = p.magnitude <= FaceRadius;
                    // Cells that straddle the edge are pulled onto the circle so the face stays round.
                    Vector2 shown = inside[at] ? p : p.normalized * FaceRadius;
                    depth[at] = Carve(shown, outlines, out cavity[at]);
                    vertices[at] = new Vector3(shown.x, shown.y, Front + depth[at]);
                    coords[at] = shown / (FaceRadius * 2f) + new Vector2(0.5f, 0.5f);
                }
            var parts = new List<int>[6];
            for (int i = 0; i < parts.Length; i++) parts[i] = new List<int>();
            for (int y = 0; y < cells; y++)
                for (int x = 0; x < cells; x++)
                {
                    int a = y * (cells + 1) + x, b = a + cells + 1, c = a + 1, d = b + 1;
                    if (!inside[a] && !inside[b] && !inside[c] && !inside[d]) continue;
                    Add(parts, depth, cavity, a, b, c);
                    Add(parts, depth, cavity, c, b, d);
                }
            var mesh = new Mesh { name = "Carved heart", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.uv = coords;
            mesh.subMeshCount = parts.Length;
            for (int i = 0; i < parts.Length; i++) mesh.SetTriangles(parts[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            Show(parent, "Face", mesh, _stone, _carving, _floor[0], _floor[1], _floor[2], _floor[3]);
        }

        private static void Add(List<int>[] parts, float[] depth, int[] cavity, int a, int b, int c)
        {
            float deep = (depth[a] + depth[b] + depth[c]) / 3f;
            int chamber = cavity[a] >= 0 ? cavity[a] : cavity[b] >= 0 ? cavity[b] : cavity[c];
            int part = chamber >= 0 && deep > Recess * 0.93f ? 2 + chamber : deep > 0.012f ? 1 : 0;
            parts[part].Add(a); parts[part].Add(b); parts[part].Add(c);
        }

        private static float Carve(Vector2 p, Vector2[][] outlines, out int chamber)
        {
            chamber = -1;
            float nearest = -10f;
            for (int i = 0; i < outlines.Length; i++)
            {
                float into = Inward(p, outlines[i]);
                nearest = Mathf.Max(nearest, into);
                float floor = into - 0.028f;
                if (floor <= 0f) continue;
                chamber = i;
                return Recess * Mathf.SmoothStep(0f, 1f, floor / 0.075f);
            }
            // A groove round the whole muscle, then the vessels outlined above and behind it.
            if (nearest > -0.085f) return nearest < -0.02f ? 0.075f : 0f;
            float depth = 0f;
            foreach (var group in Vessels)
            {
                float outside = 10f;
                foreach (var line in group)
                    for (int i = 3; i + 1 < line.Length; i += 2)
                        outside = Mathf.Min(outside, Distance(p, Sheet(line[i - 2], line[i - 1]), Sheet(line[i], line[i + 1])) - line[0] * Unit * 0.5f);
                if (outside < -0.03f) depth = 0.02f;
                else if (outside < 0.03f) depth = 0.085f;
            }
            return depth;
        }

        // Catmull-Rom through the outline points, in gate metres.
        private static Vector2[] Smooth(float[] sheet)
        {
            int n = sheet.Length / 2;
            var points = new Vector2[n];
            for (int i = 0; i < n; i++) points[i] = Sheet(sheet[i * 2], sheet[i * 2 + 1]);
            const int steps = 8;
            var smooth = new Vector2[n * steps];
            for (int i = 0; i < n; i++)
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    Vector2 a = points[(i + n - 1) % n], b = points[i], c = points[(i + 1) % n], d = points[(i + 2) % n];
                    smooth[i * steps + s] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
                }
            return smooth;
        }

        // Distance to the outline: positive inside it, negative outside.
        private static float Inward(Vector2 p, Vector2[] outline)
        {
            bool inside = false;
            float best = 10f;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[i], b = outline[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                best = Mathf.Min(best, Distance(p, a, b));
            }
            return inside ? best : -best;
        }

        private static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }

        // Spins a (radius, depth) profile round the gate's axis.
        private static Mesh Revolve(Vector2[] profile)
        {
            const int around = 80;
            var vertices = new List<Vector3>();
            var coords = new List<Vector2>();
            var triangles = new List<int>();
            float along = 0f;
            for (int k = 0; k < profile.Length - 1; k++)
            {
                int first = vertices.Count;
                float next = along + Vector2.Distance(profile[k], profile[k + 1]) * 0.8f;
                for (int s = 0; s <= around; s++)
                {
                    float angle = s * Mathf.PI * 2f / around;
                    var out_ = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    vertices.Add(out_ * profile[k].x + Vector3.forward * profile[k].y);
                    vertices.Add(out_ * profile[k + 1].x + Vector3.forward * profile[k + 1].y);
                    coords.Add(new Vector2(s * 6f / around, along));
                    coords.Add(new Vector2(s * 6f / around, next));
                }
                along = next;
                for (int s = 0; s < around; s++)
                {
                    int i = first + s * 2;
                    triangles.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
                }
            }
            var mesh = new Mesh { name = "Ring" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, coords);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Curved arms that thin to nothing at both ends, drawn from the inside out.
        private static Mesh Spiral(int arms, float outer, float inner, float width)
        {
            const int steps = 40;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int arm = 0; arm < arms; arm++)
            {
                float start = arm * Mathf.PI * 2f / arms;
                int first = vertices.Count;
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    float angle = start + t * 2.4f + Mathf.Sin(t * 9f + arm * 1.7f) * 0.07f;
                    float radius = Mathf.Lerp(inner, outer, t);
                    float half = width * 0.5f * Mathf.Sin(t * Mathf.PI);
                    var along = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    vertices.Add(along * (radius - half));
                    vertices.Add(along * (radius + half));
                }
                for (int s = 0; s < steps; s++)
                {
                    int i = first + s * 2;
                    triangles.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3, i, i + 1, i + 2, i + 1, i + 3, i + 2 });
                }
            }
            var mesh = new Mesh { name = "Swirl" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            var normals = new Vector3[vertices.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.back;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh Fan(float radius, float z, bool toViewer)
        {
            const int around = 80;
            var vertices = new Vector3[around + 1];
            var colors = new Color[around + 1];
            var uv = new Vector2[around + 1];
            var triangles = new int[around * 3];
            vertices[0] = new Vector3(0f, 0f, z);
            uv[0] = new Vector2(0.5f, 0.5f);
            for (int s = 0; s < around; s++)
            {
                float angle = s * Mathf.PI * 2f / around;
                vertices[s + 1] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);
                uv[s + 1] = new Vector2(0.5f, 0.5f);
                int next = (s + 1) % around + 1;
                triangles[s * 3] = 0;
                triangles[s * 3 + 1] = toViewer ? next : s + 1;
                triangles[s * 3 + 2] = toViewer ? s + 1 : next;
            }
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            var mesh = new Mesh { name = "Disc" };
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A few pale sparks drifting round inside the depth.
        private ParticleSystem Motes(Transform parent)
        {
            Transform child = Child("Portal motes", parent);
            child.localPosition = new Vector3(0f, 0f, -0.05f);
            var system = child.gameObject.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.6f), new Color(1f, 0.66f, 0.18f));
            main.maxParticles = 40;
            main.prewarm = false;
            var emission = system.emission;
            emission.rateOverTime = 7f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.8f;
            var drift = system.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.Local;
            drift.orbitalZ = new ParticleSystem.MinMaxCurve(0.7f);
            drift.radial = new ParticleSystem.MinMaxCurve(-0.22f);
            var fade = system.sizeOverLifetime;
            fade.enabled = true;
            fade.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _spark != null ? _spark : _flash;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }
    }
}
