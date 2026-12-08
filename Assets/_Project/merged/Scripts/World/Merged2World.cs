using System;
using System.Collections.Generic;
using Echoheart.AI;
using Echoheart.Combat;
using Echoheart.Core;
using Echoheart.UI;
using UnityEngine;
using UnityEngine.AI;

namespace Echoheart.World
{
    /// <summary>
    /// Merged2's scene-local integration: every boss is independent, the fourth
    /// local defeat unlocks completion, and only the player's entry closes a fight wall.
    /// No legacy scene or shared boss/flow implementation is changed.
    /// </summary>
    [DefaultExecutionOrder(-425)]
    public sealed class Merged2World : MonoBehaviour, IResettable
    {
        [SerializeField] private SessionFlowV13 _flow;
        [SerializeField] private BossBrain[] _sideBosses;
        [SerializeField] private BossBrain _celestialPrefab;
        [SerializeField] private Transform _sanctumRoot;
        [SerializeField] private GameObject _fightWall;
        [SerializeField] private GameObject _portalDormant;
        [SerializeField] private GameObject _portalAwake;
        [SerializeField] private Transform _portalSwirl;
        [SerializeField] private WorldToastV110 _toast;

        private readonly Merged2Progress _progress = new Merged2Progress();
        private readonly BossBrain[] _bosses = new BossBrain[4];
        private readonly Health[] _health = new Health[4];
        private readonly Action[] _defeated = new Action[4];
        private NavMeshData _navigation;
        private NavMeshDataInstance _navigationInstance;
        private bool _completed, _portalEntered;
        private int _bonusGiven;
        private Material _stone, _ice, _gold;
        private Transform _directionSign, _view;

        public static readonly string[] BossNames = { "Stone Knight", "Cinder Colossus", "Frost Warden", "Celestial Sentinel" };
        public static readonly string[] AreaNames = { "Elderwood Arena", "Spring Grotto", "Frostveil Cave", "Celestial Clearing" };
        public static readonly string[] Weaknesses = { "SWORD", "ICE", "FIRE", "ANY POWER" };
        public static readonly Vector3 Lake = new Vector3(53.2f, 5.02f, 2f);
        public static readonly Vector3 IceGate = new Vector3(87f, 0f, -67f);
        public static readonly Vector3 IceLanding = new Vector3(148f, 8.15f, -76f);
        public SessionFlowV13 Flow => _flow;
        public int Pieces => _progress.Count;
        public bool PortalReady => _progress.Complete;
        public bool Defeated(int index) => _progress.Claimed(index);
        public BossBrain Boss(int index) => index >= 0 && index < _bosses.Length ? _bosses[index] : null;
        public Health BossHealth(int index) => index >= 0 && index < _health.Length ? _health[index] : null;
        public Vector3 MapPosition(int index) => index == 1 ? new Vector3(-28f, 6.5f, 39.6f) :
            _bosses[index] != null ? _bosses[index].transform.position : Vector3.zero;
        public Vector3 PlayerMapPosition => _flow.Player.Player.position.x > 275f ? MapPosition(1) : _flow.Player.Player.position;
        public int ActiveBoss
        {
            get
            {
                if (_flow == null || _flow.Player == null || _flow.Player.Player == null) return -1;
                for (int i = 0; i < _bosses.Length; i++)
                    if (_bosses[i] != null && _bosses[i].EncounterBegun && !_progress.Claimed(i) &&
                        Vector3.Distance(_flow.Player.Player.position, _bosses[i].transform.position) < 48f) return i;
                return -1;
            }
        }

        private void OnEnable() => GameEvents.StateChanged += StateChanged;
        private void OnDisable() => GameEvents.StateChanged -= StateChanged;

        private void Start()
        {
            if (_flow == null || _celestialPrefab == null || _sanctumRoot == null || _sideBosses == null || _sideBosses.Length != 3)
            {
                Debug.LogError("Merged2 needs flow, three authored bosses, the Celestial prefab and its arena floor.", this);
                enabled = false;
                return;
            }
            if (_fightWall != null) _fightWall.SetActive(false);
            _flow.SetCompletionGate(() => _progress.Complete);
            BuildCelestialNavigation();
            for (int i = 0; i < 3; i++) _bosses[i] = _sideBosses[i];
            _bosses[3] = Instantiate(_celestialPrefab, new Vector3(-79f, 3.2f, -84f), Quaternion.Euler(0, 90, 0));
            _bosses[3].name = "Celestial Sentinel";
            for (int i = 0; i < _bosses.Length; i++)
            {
                if (_bosses[i] == null) continue;
                int index = i;
                _health[i] = _bosses[i].GetComponent<Health>();
                _defeated[i] = () => Claim(index);
                _bosses[i].Defeated += _defeated[i];
                if (_bosses[i].IsMainBoss) Debug.LogError("Merged2 bosses must use the scene-local side-boss contract.", _bosses[i]);
            }
            CreateIceRoute();
            Physics.SyncTransforms();
            if (Camera.main != null) _view = Camera.main.transform;
            RefreshPortal();
        }

        private void BuildCelestialNavigation()
        {
            var agent = _celestialPrefab.GetComponent<NavMeshAgent>();
            if (agent == null) return;
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(agent.agentTypeID);
            settings.agentRadius = agent.radius;
            settings.agentHeight = agent.height;
            var sources = new List<NavMeshBuildSource>();
            Physics.SyncTransforms();
            NavMeshBuilder.CollectSources(_sanctumRoot, Layers.EnvironmentMask, NavMeshCollectGeometry.PhysicsColliders,
                0, new List<NavMeshBuildMarkup>(), sources);
            _navigation = NavMeshBuilder.BuildNavMeshData(settings, sources,
                new Bounds(new Vector3(-72, 6, -84), new Vector3(36, 14, 36)), Vector3.zero, Quaternion.identity);
            if (_navigation != null) _navigationInstance = NavMesh.AddNavMeshData(_navigation);
            if (!_navigationInstance.valid) Debug.LogError("Merged2: Celestial navigation could not be built.", this);
        }

        private void Claim(int index)
        {
            if (!_progress.TryClaim(index)) return;
            Health player = _flow.Player.Health;
            if (player != null) { player.SetBonusMax(player.BonusMax + 1); _bonusGiven++; }
            if (_toast != null)
                _toast.Show(new ToastNoticeV110("merged2:boss:" + index, ToastKindV110.Objective,
                    BossNames[index].ToUpperInvariant() + " DEFEATED",
                    "+1 maximum health. Echo Heart: " + Pieces + " / 4." + (PortalReady ? " Return to the lake portal." : " Choose any remaining guardian.")));
            if (index == 3 && _fightWall != null) _fightWall.SetActive(false);
            if (PortalReady && !_completed)
            {
                _completed = true;
                // The original flow remains the only owner of the completion transaction.
                GameEvents.RaiseBossDefeated();
            }
            RefreshPortal();
        }

        private void Update()
        {
            if (_flow == null || _flow.State != GameState.Playing || _flow.Player.Player == null) return;
            if (_directionSign != null && _view != null) _directionSign.rotation = _view.rotation;
            if (PortalReady && _portalSwirl != null) _portalSwirl.Rotate(0, 0, 90f * Time.deltaTime, Space.Self);
            Vector3 player = _flow.Player.Player.position;
            Vector2 centre = new Vector2(player.x + 72f, player.z + 84f);
            if (!_progress.Claimed(3) && centre.sqrMagnitude < 11f * 11f && Mathf.Abs(player.y - 3f) < 6f && _bosses[3] != null)
            {
                _bosses[3].BeginEncounter();
                if (_fightWall != null) _fightWall.SetActive(true);
            }
            // Three-dimensional arrival check avoids completing from above/below the island.
            Vector3 toLake = player - Lake;
            if (!_portalEntered && PortalReady && new Vector2(toLake.x, toLake.z).sqrMagnitude < 1.8f * 1.8f && Mathf.Abs(toLake.y) < 3f)
                _portalEntered = _flow.CompleteFromHeart();
        }

        private void StateChanged(GameState state)
        {
            if (state == GameState.Dead || state == GameState.Title || state == GameState.Complete)
                if (_fightWall != null) _fightWall.SetActive(false);
        }

        public void ResetFor(RetryScope scope)
        {
            if (_fightWall != null) _fightWall.SetActive(false);
            if (scope != RetryScope.NewGame) return;
            if (_flow != null && _flow.Player.Health != null && _bonusGiven > 0)
                _flow.Player.Health.SetBonusMax(Mathf.Max(0, _flow.Player.Health.BonusMax - _bonusGiven));
            _bonusGiven = 0;
            _progress.Reset();
            _completed = _portalEntered = false;
            RefreshPortal();
        }

        private void RefreshPortal()
        {
            if (_portalDormant != null) _portalDormant.SetActive(!PortalReady);
            if (_portalAwake != null) _portalAwake.SetActive(PortalReady);
        }

        private void CreateIceRoute()
        {
            _stone = Material("Merged2 causeway", new Color(.18f, .27f, .32f));
            _ice = Material("Merged2 frostglass", new Color(.35f, .82f, .90f));
            _gold = Material("Merged2 brass", new Color(.84f, .67f, .34f));
            Vector3 from = Ground(new Vector3(96, 0, -76)) + Vector3.up * .10f;
            Vector3 to = new Vector3(145, 8, -76);
            // Clear only tall invisible border colliders crossing the authored passage.
            foreach (Collider col in Physics.OverlapBox(new Vector3(120, 15, -76), new Vector3(2, 28, 4), Quaternion.identity, Layers.EnvironmentMask))
                if (col is BoxCollider && col.bounds.size.y > 50f) col.enabled = false;
            Vector3 delta = to - from;
            float length = delta.magnitude;
            var bridge = new GameObject("Frostveil causeway");
            bridge.transform.SetParent(transform, false);
            bridge.transform.position = (from + to) * .5f;
            bridge.transform.rotation = Quaternion.LookRotation(delta);
            Box("Continuous walkable deck", bridge.transform, new Vector3(0, -.15f, 0), new Vector3(6f, .3f, length + 2), _stone, true);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Causeway handrail", bridge.transform, new Vector3(side * 3f, .85f, 0), new Vector3(.16f, .2f, length), _gold, true);
                for (int i = 0; i < 8; i++)
                    Box("Frost lantern", bridge.transform, new Vector3(side * 3f, .45f, -length * .5f + i * length / 7f), new Vector3(.25f, 1.1f, .25f), _ice, false);
            }
            // A short, obvious route remains available even if a local terrain edit
            // changes the long approach. Arrival points are outside both gate triggers.
            Vector3 gate = Ground(IceGate) + Vector3.up * .1f;
            CreateGate("FROSTVEIL", gate, IceLanding, "Frostveil Cave");
            CreateGate("RETURN TO THE ISLAND", new Vector3(142, 8.15f, -76), gate + Vector3.back * 5f, "Island Clearing");
            CreateSign("FROSTVEIL  /  ICE GUARDIAN", gate + new Vector3(0, 3.9f, 0));
        }

        private void CreateGate(string name, Vector3 position, Vector3 destination, string arrival)
        {
            var root = new GameObject("Waygate - " + name);
            root.transform.SetParent(transform, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0, 90, 0);
            root.layer = Layers.Trigger;
            Box("Left pillar", root.transform, new Vector3(-1.7f, 1.7f, 0), new Vector3(.45f, 3.4f, .55f), _stone, true);
            Box("Right pillar", root.transform, new Vector3(1.7f, 1.7f, 0), new Vector3(.45f, 3.4f, .55f), _stone, true);
            Box("Frostglass lintel", root.transform, new Vector3(0, 3.5f, 0), new Vector3(3.85f, .35f, .65f), _ice, false);
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true; trigger.center = new Vector3(0, 1.5f, 0); trigger.size = new Vector3(2.8f, 3, 1.3f);
            root.AddComponent<Merged2Waygate>().Bind(_flow, destination, _toast, arrival);
        }

        private void CreateSign(string text, Vector3 position)
        {
            var go = new GameObject("Frostveil direction");
            go.transform.SetParent(transform, false); go.transform.position = position;
            _directionSign = go.transform;
            var label = go.AddComponent<TextMesh>(); label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<Renderer>().sharedMaterial = label.font.material;
            label.text = text; label.characterSize = .15f; label.fontSize = 42;
            label.anchor = TextAnchor.MiddleCenter; label.color = new Color(.65f, .97f, 1f);
            go.transform.rotation = Quaternion.Euler(0, 180, 0);
        }

        private static Vector3 Ground(Vector3 position)
        {
            if (Physics.Raycast(new Vector3(position.x, 90, position.z), Vector3.down, out RaycastHit hit, 150, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore))
                position.y = hit.point.y;
            else position.y = 4f;
            return position;
        }

        private Material Material(string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            var material = new Material(shader) { name = name, color = color };
            return material;
        }

        private static void Box(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool collision)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name; box.layer = Layers.Environment; box.transform.SetParent(parent, false);
            box.transform.localPosition = position; box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) { box.GetComponent<Collider>().enabled = false; Destroy(box.GetComponent<Collider>()); }
        }

        private void OnDestroy()
        {
            if (_flow != null) _flow.SetCompletionGate(null);
            for (int i = 0; i < _bosses.Length; i++) if (_bosses[i] != null && _defeated[i] != null) _bosses[i].Defeated -= _defeated[i];
            if (_bosses[3] != null) Destroy(_bosses[3].gameObject);
            if (_navigationInstance.valid) _navigationInstance.Remove();
            if (_navigation != null) Destroy(_navigation);
            if (_stone != null) Destroy(_stone); if (_ice != null) Destroy(_ice); if (_gold != null) Destroy(_gold);
        }
    }
}
