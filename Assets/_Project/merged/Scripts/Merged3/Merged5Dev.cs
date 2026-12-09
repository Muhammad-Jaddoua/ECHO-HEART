using System.Collections;
using System.Collections.Generic;
using Echoheart.Combat;
using Echoheart.Core;
using Echoheart.World;
using UnityEngine;

namespace Echoheart.UI
{
    /// <summary>
    /// Developer mode, switched on in Settings → Adventure. While it is on, the Developer tab offers shortcuts for
    /// demos and testing: show any mood, take any power, jump to any area, not take damage, defeat the guardians and
    /// open the lake portal. It is off every time the game starts and never changes a scene that does not have it.
    /// </summary>
    public sealed class Merged5Dev : MonoBehaviour
    {
        private static readonly string[] PowerNames = { "None", "Sword", "Ice", "Fire" };
        private static readonly string[] SpotNames = { "Start meadow", "Amber forest", "Knight arena", "Fire dungeon", "Ice cave", "Celestial sanctum", "Lake gate" };

        [SerializeField] private Merged3World _world;
        [SerializeField] private SessionFlowV13 _flow;
        [SerializeField] private Merged4Gate _gate;
        [Tooltip("Sword, Ice, Fire, in that order.")]
        [SerializeField] private AbilityDefinition[] _powers = new AbilityDefinition[3];

        public static Merged5Dev Current { get; private set; }

        public bool On { get; private set; }
        public bool God { get; private set; }
        public bool ShowFps { get; private set; }

        private int _mood = -1, _power, _spot;
        private Vector3 _start;
        private bool _haveStart;
        private float _fps;
        private Coroutine _portalRun;

        private void Awake() => Current = this;

        private void OnEnable() => GameEvents.StateChanged += HandleState;

        private void OnDisable()
        {
            GameEvents.StateChanged -= HandleState;
            SetOn(false);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        // The first time play starts, the player stands at the start of the adventure: remember it for the teleport list.
        private void HandleState(GameState state)
        {
            if (state != GameState.Playing || _haveStart || _flow == null || _flow.Player == null || _flow.Player.Player == null) return;
            _start = _flow.Player.Player.position;
            _haveStart = true;
        }

        public void SetOn(bool on)
        {
            if (On == on) return;
            On = on;
            if (on) return;
            // Switching it off puts everything back, so a demo can never be left half cheated.
            SetMood(-1);
            SetGod(false);
            ShowFps = false;
            if (_portalRun != null) StopCoroutine(_portalRun);
            _portalRun = null;
        }

        // ---------------- moods ----------------

        public string MoodName
        {
            get
            {
                if (_mood < 0) return "Automatic";
                var moods = Moods();
                return _mood < moods.Count ? Pretty(moods[_mood].name) : "Automatic";
            }
        }

        private static List<AtmosphereMood> Moods() => AtmosphereDirector.Current != null ? AtmosphereDirector.Current.AllMoods() : new List<AtmosphereMood>();

        private static string Pretty(string asset) => asset.StartsWith("Mood_") ? asset.Substring(5).Replace('_', ' ') : asset;

        /// <summary>Steps through Automatic and every mood in the scene.</summary>
        public void CycleMood(int step)
        {
            var director = AtmosphereDirector.Current;
            if (director == null) return;
            SetMood(Mathf.Clamp(_mood, -1, Moods().Count - 1) + step);
        }

        private void SetMood(int index)
        {
            var director = AtmosphereDirector.Current;
            if (director == null) { _mood = -1; return; }
            int count = Moods().Count;
            _mood = index < -1 ? count - 1 : index >= count ? -1 : index;
            director.Forced = _mood < 0 ? null : Moods()[_mood];
        }

        // ---------------- player ----------------

        public string PowerName => PowerNames[_power];

        public void CyclePower(int step)
        {
            if (_flow == null || _flow.Player == null) return;
            _power = (_power + step + PowerNames.Length) % PowerNames.Length;
            _flow.Player.ApplyAbility(_power == 0 || _powers == null || _power > _powers.Length ? null : _powers[_power - 1]);
        }

        public void ToggleGod() => SetGod(!God);

        private void SetGod(bool on)
        {
            God = on;
            if (_flow == null || _flow.Player == null || _flow.Player.Health == null) return;
            _flow.Player.Health.AmountModifier = on ? (System.Func<DamageInfo, int>)(_ => 0) : null;
        }

        public void HealFull()
        {
            if (_flow != null && _flow.Player != null) _flow.Player.RestoreHealth();
        }

        public void ToggleFps() => ShowFps = !ShowFps;

        /// <summary>Collects every relic still out there (sealed and chest ones too). Returns how many were added.</summary>
        public int CollectAllRelics()
        {
            RelicCounterV13 counter = _flow != null ? _flow.Relics : null;
            if (counter == null || counter.Relics == null) return 0;
            int added = 0;
            foreach (HiddenRelicV12 relic in counter.Relics)
            {
                if (relic == null || relic.Collected) continue;
                relic.Collect();
                added++;
            }
            // Publish now rather than on the counter's next poll, so the HUD and the all-relics reward react at once.
            counter.Refresh(true);
            return added;
        }

        // ---------------- places ----------------

        public string SpotName => SpotNames[_spot];

        public void CycleSpot(int step) => _spot = (_spot + step + SpotNames.Length) % SpotNames.Length;

        public bool TeleportNow()
        {
            if (_flow == null || _flow.Player == null || _flow.Player.Player == null) return false;
            Vector3 at = SpotPosition(_spot);
            _flow.Player.Teleport(at, Quaternion.identity);
            return true;
        }

        private Vector3 SpotPosition(int spot)
        {
            switch (spot)
            {
                case 0: return _haveStart ? _start : _flow.Player.Player.position;
                case 1: return Ground(new Vector3(-30f, 40f, -50f));
                case 2: return Beside(0, new Vector3(0f, 0.6f, -8f));
                case 3: return new Vector3(320f, 20.7f, 40f);
                case 4: return Beside(2, new Vector3(0f, 0.6f, -10f));
                case 5: return Beside(3, new Vector3(-9f, 0.6f, 0f));
                // A few metres beside the disc, on the island itself (south of it is the lake).
                default: return Ground(new Vector3(56f, 14f, 2f));
            }
        }

        private Vector3 Beside(int boss, Vector3 offset)
        {
            var brain = _world != null ? _world.Boss(boss) : null;
            return brain != null ? brain.transform.position + offset : _start;
        }

        private static Vector3 Ground(Vector3 from)
        {
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 120f, Layers.EnvironmentMask)) from.y = hit.point.y + 0.4f;
            return from;
        }

        // ---------------- story shortcuts ----------------

        public bool Busy => _portalRun != null;

        /// <summary>
        /// Defeats the guardians that are still standing, takes the player to the lake gate and places the echoes one by
        /// one. The echoes fly in real play time, so the game has to be resumed to watch them.
        /// </summary>
        public void OpenPortal()
        {
            if (_portalRun != null || _world == null || _gate == null) return;
            _portalRun = StartCoroutine(OpenPortalRoutine());
        }

        private IEnumerator OpenPortalRoutine()
        {
            for (int i = 0; i < 4; i++)
            {
                if (_world.Defeated(i)) continue;
                Health health = _world.BossHealth(i);
                if (health == null) continue;
                health.ResetHealth(); // clears any invulnerability window, which cannot run out while the game is paused
                health.TryApplyDamage(new DamageInfo(99999, health.transform.position, Vector3.down, Team.Player, AttackIds.Next(), gameObject));
            }
            yield return null;
            TeleportTo(6);
            float give = Time.realtimeSinceStartup + 40f;
            while (_gate.PlacedCount < 4 && Time.realtimeSinceStartup < give)
            {
                for (int i = 0; i < 4; i++)
                    if (!_gate.IsPlaced(i) && _gate.Place(i)) break;
                yield return new WaitForSecondsRealtime(0.3f);
            }
            _portalRun = null;
        }

        private void TeleportTo(int spot)
        {
            if (_flow == null || _flow.Player == null) return;
            _flow.Player.Teleport(SpotPosition(spot), Quaternion.identity);
        }

        // ---------------- on-screen frame rate ----------------

        private void Update()
        {
            if (ShowFps) _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.05f);
        }

        private void OnGUI()
        {
            if (!ShowFps) return;
            GUI.Label(new Rect(Screen.width * 0.5f - 60f, 6f, 120f, 24f), Mathf.RoundToInt(_fps) + " fps");
        }
    }
}
